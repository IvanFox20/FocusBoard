using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.PauseSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.PauseSession;

public class PauseSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly PauseSessionHandler _handler;

    public PauseSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new PauseSessionHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_session_not_found()
    {
        var dto = await _handler.Handle(99999, CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_sets_paused_at_and_last_heartbeat()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var dto = await _handler.Handle(session.Id, CancellationToken.None);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.NotNull(dto);
        Assert.NotNull(dto.PausedAt);

        var saved = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.NotNull(saved!.PausedAt);
        Assert.NotNull(saved.LastHeartbeatAt);
        Assert.InRange(saved.PausedAt!.Value, before, after);
        Assert.InRange(saved.LastHeartbeatAt!.Value, before, after);
    }

    [Fact]
    public async Task Handle_is_idempotent_when_already_paused()
    {
        var existingPausedAt = DateTimeOffset.UtcNow.AddMinutes(-3);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            PausedAt = existingPausedAt,
            LastHeartbeatAt = existingPausedAt,
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(existingPausedAt, dto.PausedAt);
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
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
    }
}