using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.ResumeSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.ResumeSession;

public class ResumeSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly ResumeSessionHandler _handler;

    public ResumeSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new ResumeSessionHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_session_not_found()
    {
        var dto = await _handler.Handle(99999, CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_accumulates_pause_time_and_clears_paused_at()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = now.AddMinutes(-10),
            PausedAt = now.AddMinutes(-3),       // 3 минуты на паузе
            LastHeartbeatAt = now.AddMinutes(-3),
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Null(dto.PausedAt);
        Assert.InRange(dto.TotalPausedSeconds, 175, 185);  // ~180 сек (3 мин)
    }

    [Fact]
    public async Task Handle_sets_last_heartbeat_on_resume()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = now.AddMinutes(-10),
            PausedAt = now.AddMinutes(-3),
            LastHeartbeatAt = now.AddMinutes(-3),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        await _handler.Handle(session.Id, CancellationToken.None);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);

        var saved = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.NotNull(saved!.LastHeartbeatAt);
        Assert.InRange(saved.LastHeartbeatAt!.Value, before, after);
    }

    [Fact]
    public async Task Handle_accumulates_multiple_pauses()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = now.AddMinutes(-30),
            PausedAt = now.AddMinutes(-2),
            LastHeartbeatAt = now.AddMinutes(-2),
            TotalPausedSeconds = 300,             // уже 5 минут на паузе в прошлом
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        // 300 + 120 = 420 (7 минут)
        Assert.InRange(dto.TotalPausedSeconds, 415, 425);
    }

    [Fact]
    public async Task Handle_is_idempotent_when_not_paused()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            PausedAt = null,
            TotalPausedSeconds = 60,
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(60, dto.TotalPausedSeconds);  // не изменилось
    }

    [Fact]
    public async Task Handle_returns_null_for_non_running_session()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Completed,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_invalidates_active_session_cache()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            PausedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
    }
}