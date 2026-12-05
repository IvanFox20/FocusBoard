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
    private readonly int _projectId;
    private readonly int _taskId;

    public CompleteSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CompleteSessionHandler(_testDb.Db, _cache);

        var project = new Project { Name = "Test", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();
        _projectId = project.Id;

        var task = new TaskItem { Title = "Task", ProjectId = _projectId, SortOrder = 1 };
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
    public async Task Handle_completes_running_session_and_computes_duration()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Completed, dto.Status);
        Assert.NotNull(dto.EndedAt);
        // ~600 секунд (10 минут), допуск 5 сек на время выполнения теста
        Assert.InRange(dto.ActualDurationSeconds!.Value, 595, 605);
    }

    [Fact]
    public async Task Handle_is_idempotent_for_already_completed_session()
    {
        var completedAt = DateTime.UtcNow.AddMinutes(-5);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Completed,
            StartedAt = DateTime.UtcNow.AddMinutes(-30),
            EndedAt = completedAt,
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Equal(SessionStatus.Completed, dto!.Status);
        Assert.Equal(completedAt, dto.EndedAt);
        Assert.Equal(1500, dto.ActualDurationSeconds);
    }

    [Fact]
    public async Task Handle_returns_interrupted_status_unchanged()
    {
        var endedAt = DateTime.UtcNow.AddMinutes(-5);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Interrupted,
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            EndedAt = endedAt,
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 300
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Equal(SessionStatus.Interrupted, dto!.Status);
        Assert.Equal(300, dto.ActualDurationSeconds);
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
    public async Task Handle_invalidates_task_cache_for_focus_with_task()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddSeconds(-60),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains($"tasks:project={_projectId}:status=any", _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_does_not_invalidate_task_cache_for_break()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.ShortBreak,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddSeconds(-60),
            PlannedDurationSeconds = 300
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        // Перерыв не меняет прогресс задачи — кэш задач не трогаем
        Assert.DoesNotContain($"tasks:project={_projectId}:status=any", _cache.RemovedKeys);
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