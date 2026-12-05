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
    private readonly int _taskId;

    public InterruptSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new InterruptSessionHandler(_testDb.Db, _cache);

        var project = new Project { Name = "Test", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();

        var task = new TaskItem { Title = "Task", ProjectId = project.Id, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        _testDb.Db.SaveChanges();
        _taskId = task.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_session_not_found()
    {
        var dto = await _handler.Handle(99999, CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_interrupts_running_session()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Interrupted, dto.Status);
        Assert.NotNull(dto.EndedAt);
        Assert.InRange(dto.ActualDurationSeconds!.Value, 295, 305);
    }

    [Fact]
    public async Task Handle_is_idempotent_for_already_interrupted_session()
    {
        var endedAt = DateTime.UtcNow.AddMinutes(-10);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Interrupted,
            StartedAt = DateTime.UtcNow.AddMinutes(-20),
            EndedAt = endedAt,
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 600
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Equal(SessionStatus.Interrupted, dto!.Status);
        Assert.Equal(endedAt, dto.EndedAt);
        Assert.Equal(600, dto.ActualDurationSeconds);
    }

    [Fact]
    public async Task Handle_invalidates_active_session_cache()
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

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_invalidates_stats_cache()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.StatsTag, _cache.RemovedTags);
    }
}