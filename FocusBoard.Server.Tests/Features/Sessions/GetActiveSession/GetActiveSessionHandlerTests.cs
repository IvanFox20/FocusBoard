using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetActiveSessionHandler _handler;

    public GetActiveSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetActiveSessionHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_no_active_session()
    {
        var dto = await _handler.Handle(CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_active_session_with_computed_remaining()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddSeconds(-60),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(session.Id, dto.Id);
        Assert.InRange(dto.ElapsedSeconds, 58, 62);
        Assert.InRange(dto.RemainingSeconds, 1438, 1442);
        Assert.Equal(1500, dto.PlannedDurationSeconds);
    }

    [Fact]
    public async Task Handle_closes_stale_session_and_returns_null()
    {
        var stale = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddHours(-2),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(stale);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Null(dto);

        var closed = await _testDb.Db.PomodoroSessions.FindAsync(stale.Id);
        Assert.Equal(SessionStatus.Interrupted, closed!.Status);
        Assert.NotNull(closed.EndedAt);
        Assert.Equal(1500, closed.ActualDurationSeconds);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_ignores_completed_and_interrupted_sessions()
    {
        _testDb.Db.PomodoroSessions.AddRange(
            new PomodoroSession
            {
                Mode = SessionMode.Focus,
                Status = SessionStatus.Completed,
                StartedAt = DateTime.UtcNow.AddHours(-1),
                EndedAt = DateTime.UtcNow.AddMinutes(-35),
                PlannedDurationSeconds = 1500,
                ActualDurationSeconds = 1500
            },
            new PomodoroSession
            {
                Mode = SessionMode.Focus,
                Status = SessionStatus.Interrupted,
                StartedAt = DateTime.UtcNow.AddMinutes(-40),
                EndedAt = DateTime.UtcNow.AddMinutes(-35),
                PlannedDurationSeconds = 1500,
                ActualDurationSeconds = 300
            });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Null(dto);
    }
}