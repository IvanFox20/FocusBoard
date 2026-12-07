using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace FocusBoard.Server.Tests.Features.Sessions.CompleteSession;

public class CompleteSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CompleteSessionHandler _handler;
    private readonly int _userId;

    public CompleteSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CompleteSessionHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_not_found()
    {
        var dto = await _handler.Handle(_userId, 99999, CancellationToken.None);
        Assert.Null(dto);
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

        var dto = await _handler.Handle(otherUserId, sessionId, CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_completes_running_session()
    {
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Completed, dto.Status);
        Assert.InRange(dto.ActualDurationSeconds!.Value, 595, 605);
    }

    [Fact]
    public async Task Handle_is_idempotent_for_completed()
    {
        var endedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Completed,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = endedAt,
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, session.Id, CancellationToken.None);
        Assert.Equal(SessionStatus.Completed, dto!.Status);
        Assert.Equal(1500, dto.ActualDurationSeconds);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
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