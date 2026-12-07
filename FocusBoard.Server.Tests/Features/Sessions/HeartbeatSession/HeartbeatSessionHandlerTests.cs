using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.Heartbeat;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace FocusBoard.Server.Tests.Features.Sessions.Heartbeat;

public class HeartbeatSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly HeartbeatSessionHandler _handler;
    private readonly int _userId;

    public HeartbeatSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new HeartbeatSessionHandler(_testDb.Db);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_updates_last_heartbeat()
    {
        var old = DateTimeOffset.UtcNow.AddMinutes(-2);
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = old,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var ok = await _handler.Handle(_userId, session.Id, CancellationToken.None);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.True(ok);
        var updated = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.InRange(updated!.LastHeartbeatAt!.Value, before, after);
    }

    [Fact]
    public async Task Handle_returns_false_when_not_found()
    {
        Assert.False(await _handler.Handle(_userId, 99999, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_false_for_other_users_session()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();
        var sessionId = (await _testDb.Db.PomodoroSessions.SingleAsync()).Id;

        Assert.False(await _handler.Handle(otherUserId, sessionId, CancellationToken.None));
    }
}