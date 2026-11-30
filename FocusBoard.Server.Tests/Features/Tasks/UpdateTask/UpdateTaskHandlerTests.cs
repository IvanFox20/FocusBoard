using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Tasks.UpdateTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.UpdateTask;

public class UpdateTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateTaskHandler _handler;
    private readonly int _projectId;

    public UpdateTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateTaskHandler(_testDb.Db, _cache);

        var project = new Project { Name = "Проект", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();
        _projectId = project.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_task_not_found()
    {
        var result = await _handler.Handle(999,
            new UpdateTaskRequest("T", null, TaskItemPriority.Low, TaskItemStatus.Todo, null, 1),
            CancellationToken.None);

        Assert.Null(result);   // ← было Assert.False(result)
    }

    [Fact]
    public async Task Handle_updates_all_fields()
    {
        var task = SeedTask();
        var request = new UpdateTaskRequest(
            "Новое", "Новое описание", TaskItemPriority.High,
            TaskItemStatus.InProgress, 5, 10);

        var result = await _handler.Handle(task.Id, request, CancellationToken.None);

        Assert.NotNull(result);              // ← было Assert.True(result)
        Assert.Equal("Новое", result.Title);
        Assert.Equal("Новое описание", result.Description);
        Assert.Equal(TaskItemPriority.High, result.Priority);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(5, result.EstimatePomodoros);
        Assert.Equal(10, result.SortOrder);

        // Дополнительно проверяем БД — что действительно сохранилось
        var updated = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.Equal("Новое", updated!.Title);
        Assert.Equal(10, updated.SortOrder);
    }

    [Fact]
    public async Task Handle_sets_completed_at_when_moving_to_done()
    {
        var task = SeedTask();
        var before = DateTime.UtcNow.AddSeconds(-1);

        await _handler.Handle(task.Id, new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Low,
            TaskItemStatus.Done, null, 1), CancellationToken.None);

        var updated = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.NotNull(updated!.CompletedAt);
        Assert.True(updated.CompletedAt >= before);
    }

    [Fact]
    public async Task Handle_clears_completed_at_when_reopening()
    {
        var task = SeedTask();
        task.CompletedAt = DateTime.UtcNow.AddHours(-1);
        task.Status = TaskItemStatus.Done;
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(task.Id, new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Low,
            TaskItemStatus.Todo, null, 1), CancellationToken.None);

        var updated = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.Null(updated!.CompletedAt);
    }

    [Fact]
    public async Task Handle_preserves_completed_at_when_status_unchanged()
    {
        var originalCompletedAt = DateTime.UtcNow.AddHours(-1);
        var task = SeedTask();
        task.CompletedAt = originalCompletedAt;
        task.Status = TaskItemStatus.Done;
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(task.Id, new UpdateTaskRequest(
            "Изменённое название", null, TaskItemPriority.Low,
            TaskItemStatus.Done, null, 1), CancellationToken.None);

        var updated = await _testDb.Db.Tasks.FindAsync(task.Id);
        Assert.Equal(originalCompletedAt, updated!.CompletedAt);
    }

    [Fact]
    public async Task Handle_invalidates_task_and_project_caches()
    {
        var task = SeedTask();

        await _handler.Handle(task.Id, new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Low,
            TaskItemStatus.Todo, null, 1), CancellationToken.None);

        Assert.Contains($"tasks:project={_projectId}:status=any", _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
    }

    private TaskItem SeedTask()
    {
        var task = new TaskItem
        {
            Title = "Задача",
            ProjectId = _projectId,
            Status = TaskItemStatus.Todo,
            SortOrder = 1
        };
        _testDb.Db.Tasks.Add(task);
        _testDb.Db.SaveChanges();
        return task;
    }
}