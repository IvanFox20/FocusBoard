using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.DeleteTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.DeleteTask;

public class DeleteTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteTaskHandler _handler;
    private readonly int _userId;
    private readonly int _projectId;

    public DeleteTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteTaskHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var p = new Project { Name = "P", Color = "#6366f1", UserId = _userId };
        _testDb.Db.Projects.Add(p);
        _testDb.Db.SaveChanges();
        _projectId = p.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_false_when_not_found()
    {
        Assert.False(await _handler.Handle(_userId, 99999, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_false_for_other_users_task()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        var task = new TaskItem { Title = "T", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        Assert.False(await _handler.Handle(otherUserId, task.Id, CancellationToken.None));
        Assert.NotNull(await _testDb.Db.Tasks.FindAsync(task.Id));
    }

    [Fact]
    public async Task Handle_deletes_task()
    {
        var task = new TaskItem { Title = "T", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        Assert.True(await _handler.Handle(_userId, task.Id, CancellationToken.None));
        Assert.Null(await _testDb.Db.Tasks.FindAsync(task.Id));
    }

    [Fact]
    public async Task Handle_nulls_out_session_task_ids()
    {
        var task = new TaskItem { Title = "T", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            TaskItemId = task.Id,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Completed,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, task.Id, CancellationToken.None);

        var session = await _testDb.Db.PomodoroSessions.SingleAsync();
        Assert.Null(session.TaskItemId);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        var task = new TaskItem { Title = "T", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, task.Id, CancellationToken.None);

        Assert.Contains($"tasks:user={_userId}:project={_projectId}:status=any",
            _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
        Assert.Contains(CacheKeys.StatsTag(_userId), _cache.RemovedTags);
    }
}