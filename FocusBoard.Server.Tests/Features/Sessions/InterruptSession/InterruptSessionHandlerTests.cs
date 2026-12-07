using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.InterruptSession;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace FocusBoard.Server.Tests.Features.Sessions.InterruptSession;

public class InterruptSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly InterruptSessionHandler _handler;
    private readonly int _userId;

    public InterruptSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new InterruptSessionHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_not_found()
    {
        Assert.Null(await _handler.Handle(_userId, 99999, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_null_for_other_users_session()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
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
        var sessionId = (await _testDb.Db.PomodoroSessions.SingleAsync()).Id;

        Assert.Null(await _handler.Handle(otherUserId, sessionId, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_interrupts_running_session()
    {
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Interrupted, dto.Status);
        Assert.InRange(dto.ActualDurationSeconds!.Value, 295, 305);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive(_userId), _cache.RemovedKeys);
        Assert.Contains(CacheKeys.StatsTag(_userId), _cache.RemovedTags);
    }
}