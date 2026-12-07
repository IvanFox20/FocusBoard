using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.ResumeSession;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace FocusBoard.Server.Tests.Features.Sessions.ResumeSession;

public class ResumeSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly ResumeSessionHandler _handler;
    private readonly int _userId;

    public ResumeSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new ResumeSessionHandler(_testDb.Db, _cache);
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
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            PausedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();
        var sessionId = (await _testDb.Db.PomodoroSessions.SingleAsync()).Id;

        Assert.Null(await _handler.Handle(otherUserId, sessionId, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_accumulates_pause_and_clears_paused_at()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = now.AddMinutes(-10),
            PausedAt = now.AddMinutes(-3),
            LastHeartbeatAt = now.AddMinutes(-3),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Null(dto.PausedAt);
        Assert.InRange(dto.TotalPausedSeconds, 175, 185);
    }
}