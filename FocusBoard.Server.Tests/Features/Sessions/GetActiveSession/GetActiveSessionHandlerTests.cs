using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetActiveSessionHandler _handler;
    private readonly int _userId;

    public GetActiveSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetActiveSessionHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_no_active_session()
    {
        Assert.Null(await _handler.Handle(_userId, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_active_session_with_remaining()
    {
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.InRange(dto.ElapsedSeconds, 58, 62);
        Assert.InRange(dto.RemainingSeconds, 1438, 1442);
    }

    [Fact]
    public async Task Handle_does_not_return_other_users_session()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = otherUserId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        Assert.Null(await _handler.Handle(_userId, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_paused_session_with_frozen_remaining()
    {
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PausedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, CancellationToken.None);
        Assert.NotNull(dto);
        Assert.NotNull(dto.PausedAt);
        Assert.InRange(dto.ElapsedSeconds, 118, 122);
    }

    [Fact]
    public async Task Handle_closes_stale_session_at_last_heartbeat()
    {
        var started = DateTimeOffset.UtcNow.AddHours(-3);
        var lastHeartbeat = started.AddMinutes(5);

        var stale = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = started,
            LastHeartbeatAt = lastHeartbeat,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(stale);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, CancellationToken.None);
        Assert.Null(dto);

        var closed = await _testDb.Db.PomodoroSessions.FindAsync(stale.Id);
        Assert.Equal(SessionStatus.Interrupted, closed!.Status);
        Assert.Equal(lastHeartbeat, closed.EndedAt);
        Assert.InRange(closed.ActualDurationSeconds!.Value, 295, 305);
    }

    [Fact]
    public async Task Handle_does_not_close_session_when_heartbeat_recent()
    {
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        Assert.NotNull(await _handler.Handle(_userId, CancellationToken.None));
    }
}