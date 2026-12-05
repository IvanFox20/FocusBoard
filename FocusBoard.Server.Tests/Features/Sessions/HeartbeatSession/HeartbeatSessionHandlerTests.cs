using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.Heartbeat;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.Heartbeat;

public class HeartbeatSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly HeartbeatSessionHandler _handler;

    public HeartbeatSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new HeartbeatSessionHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_updates_last_heartbeat_for_running_session()
    {
        var oldHeartbeat = DateTimeOffset.UtcNow.AddMinutes(-2);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = oldHeartbeat,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var ok = await _handler.Handle(session.Id, CancellationToken.None);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.True(ok);
        var updated = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.NotNull(updated!.LastHeartbeatAt);
        Assert.InRange(updated.LastHeartbeatAt!.Value, before, after);
    }

    [Fact]
    public async Task Handle_returns_false_when_session_not_found()
    {
        var ok = await _handler.Handle(99999, CancellationToken.None);
        Assert.False(ok);
    }

    [Theory]
    [InlineData(SessionStatus.Completed)]
    [InlineData(SessionStatus.Interrupted)]
    [InlineData(SessionStatus.Skipped)]
    public async Task Handle_returns_false_for_non_running_session(SessionStatus status)
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = status,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var ok = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.False(ok);
    }
}