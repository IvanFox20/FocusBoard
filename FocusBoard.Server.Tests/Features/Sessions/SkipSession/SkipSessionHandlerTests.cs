using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.SkipSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.SkipSession;

public class SkipSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly SkipSessionHandler _handler;
    private readonly int _projectId;
    private readonly int _taskId;

    public SkipSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new SkipSessionHandler(_testDb.Db, _cache);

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
    public async Task Handle_closes_session_with_skipped_status_and_computes_duration()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Skipped, dto.Status);
        Assert.NotNull(dto.EndedAt);
        // ~600 сек (10 минут)
        Assert.InRange(dto.ActualDurationSeconds!.Value, 595, 605);
    }

    [Fact]
    public async Task Handle_accumulates_pause_before_skipping()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = now.AddMinutes(-10),
            PausedAt = now.AddMinutes(-3),
            LastHeartbeatAt = now.AddMinutes(-3),
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Skipped, dto.Status);
        Assert.Null(dto.PausedAt);
        // Работа = 10 минут - 3 минуты паузы = 7 минут = 420 сек
        Assert.InRange(dto.ActualDurationSeconds!.Value, 415, 425);
    }

    [Fact]
    public async Task Handle_is_idempotent_for_non_running_session()
    {
        var endedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Skipped,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = endedAt,
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(session.Id, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(SessionStatus.Skipped, dto.Status);
        Assert.Equal(500, dto.ActualDurationSeconds);
    }

    [Fact]
    public async Task Handle_invalidates_active_and_stats_cache()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
        Assert.Contains(CacheKeys.StatsTag, _cache.RemovedTags);
    }

    [Fact]
    public async Task Handle_invalidates_task_cache_for_focus_with_task()
    {
        var session = new PomodoroSession
        {
            TaskItemId = _taskId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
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
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 300
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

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
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(session.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.StatsTag, _cache.RemovedTags);
    }
}