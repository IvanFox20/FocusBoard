using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.UpdateTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.UpdateTask;

public class UpdateTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateTaskHandler _handler;
    private readonly int _userId;
    private readonly int _projectId;

    public UpdateTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateTaskHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var p = new Project { Name = "P", Color = "#6366f1", UserId = _userId };
        _testDb.Db.Projects.Add(p);
        _testDb.Db.SaveChanges();
        _projectId = p.Id;
    }

    public void Dispose() => _testDb.Dispose();

    private async Task<TaskItem> SeedAsync(DateTimeOffset? completedAt = null)
    {
        var task = new TaskItem
        {
            Title = "Задача",
            ProjectId = _projectId,
            Status = completedAt.HasValue ? TaskItemStatus.Done : TaskItemStatus.Todo,
            CompletedAt = completedAt,
            SortOrder = 1
        };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();
        return task;
    }

    [Fact]
    public async Task Handle_returns_null_when_not_found()
    {
        var result = await _handler.Handle(_userId, 99999,
            new UpdateTaskRequest("T", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_returns_null_for_other_users_task()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        var task = await SeedAsync();

        var result = await _handler.Handle(otherUserId, task.Id,
            new UpdateTaskRequest("Hacked", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_updates_all_fields()
    {
        var task = await SeedAsync();

        var dto = await _handler.Handle(_userId, task.Id,
            new UpdateTaskRequest("Новое", "Описание", TaskItemPriority.High,
                TaskItemStatus.InProgress, 5, 10, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        var saved = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.Equal("Новое", saved!.Title);
        Assert.Equal(10, saved.SortOrder);
    }

    [Fact]
    public async Task Handle_sets_completed_at_when_moving_to_done()
    {
        var task = await SeedAsync();
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        await _handler.Handle(_userId, task.Id,
            new UpdateTaskRequest("T", null, TaskItemPriority.Low,
                TaskItemStatus.Done, null, 1, new List<int>()),
            CancellationToken.None);

        var saved = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.NotNull(saved!.CompletedAt);
        Assert.True(saved.CompletedAt >= before);
    }

    [Fact]
    public async Task Handle_clears_completed_at_when_reopening()
    {
        var task = await SeedAsync(completedAt: DateTimeOffset.UtcNow.AddHours(-1));

        await _handler.Handle(_userId, task.Id,
            new UpdateTaskRequest("T", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);

        var saved = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.Null(saved!.CompletedAt);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        var task = await SeedAsync();

        await _handler.Handle(_userId, task.Id,
            new UpdateTaskRequest("T", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);

        Assert.Contains($"tasks:user={_userId}:project={_projectId}:status=any",
            _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
    }
}