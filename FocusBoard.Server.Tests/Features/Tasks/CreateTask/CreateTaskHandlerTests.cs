using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.CreateTask;

public class CreateTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateTaskHandler _handler;
    private readonly int _userId;
    private readonly int _projectId;

    public CreateTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateTaskHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var p = new Project { Name = "P", Color = "#6366f1", UserId = _userId };
        _testDb.Db.Projects.Add(p);
        _testDb.Db.SaveChanges();
        _projectId = p.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_for_other_users_project()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        var result = await _handler.Handle(otherUserId,
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectId, new List<int>()),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_creates_task_with_todo_status()
    {
        var dto = await _handler.Handle(_userId,
            new CreateTaskRequest("Задача", "Описание", TaskItemPriority.High, 3,
                _projectId, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(TaskItemStatus.Todo, dto.Status);
        Assert.Equal(TaskItemPriority.High, dto.Priority);
        Assert.Equal(3, dto.EstimateMinutes);
    }

    [Fact]
    public async Task Handle_assigns_incremental_sort_order()
    {
        await _handler.Handle(_userId,
            new CreateTaskRequest("1", null, TaskItemPriority.Low, null, _projectId, new List<int>()),
            CancellationToken.None);
        var second = await _handler.Handle(_userId,
            new CreateTaskRequest("2", null, TaskItemPriority.Low, null, _projectId, new List<int>()),
            CancellationToken.None);

        Assert.Equal(2, second!.SortOrder);
    }

    [Fact]
    public async Task Handle_trims_title_and_description()
    {
        var dto = await _handler.Handle(_userId,
            new CreateTaskRequest("  Задача  ", "  Описание  ", TaskItemPriority.Low,
                null, _projectId, new List<int>()),
            CancellationToken.None);

        Assert.Equal("Задача", dto!.Title);
        Assert.Equal("Описание", dto.Description);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        await _handler.Handle(_userId,
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectId, new List<int>()),
            CancellationToken.None);

        Assert.Contains($"tasks:user={_userId}:project={_projectId}:status=any",
            _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_returns_zero_progress_for_new_task()
    {
        var dto = await _handler.Handle(_userId,
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectId, new List<int>()),
            CancellationToken.None);

        Assert.Equal(0, dto!.TrackedSeconds);
        Assert.Equal(0, dto.CompletedSessionsCount);
    }
}