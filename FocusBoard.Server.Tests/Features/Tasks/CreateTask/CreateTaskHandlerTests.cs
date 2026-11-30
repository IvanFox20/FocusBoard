using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Tasks.CreateTask;

public class CreateTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateTaskHandler _handler;
    private readonly int _projectId;

    public CreateTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateTaskHandler(_testDb.Db, _cache);

        // Seed: один проект, чтобы можно было создавать в нём задачи
        var project = new Project { Name = "Проект", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();
        _projectId = project.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_project_not_found()
    {
        var request = new CreateTaskRequest(
            "Задача", null, TaskItemPriority.Medium, null, ProjectId: 999);

        var result = await _handler.Handle(request, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_creates_task_with_todo_status()
    {
        var request = new CreateTaskRequest(
            "Задача", "Описание", TaskItemPriority.High, 3, _projectId);

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(TaskItemStatus.Todo, dto.Status);
        Assert.Equal(TaskItemPriority.High, dto.Priority);
        Assert.Equal(3, dto.EstimatePomodoros);
    }

    [Fact]
    public async Task Handle_assigns_sort_order_one_to_first_task()
    {
        var dto = await _handler.Handle(
            new CreateTaskRequest("Первая", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Equal(1, dto!.SortOrder);
    }

    [Fact]
    public async Task Handle_increments_sort_order_for_each_new_task()
    {
        await _handler.Handle(
            new CreateTaskRequest("Первая", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);
        await _handler.Handle(
            new CreateTaskRequest("Вторая", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);
        var third = await _handler.Handle(
            new CreateTaskRequest("Третья", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Equal(3, third!.SortOrder);
    }

    [Fact]
    public async Task Handle_uses_separate_sort_order_per_project()
    {
        var otherProject = new Project { Name = "Другой", Color = "#222222" };
        _testDb.Db.Projects.Add(otherProject);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new CreateTaskRequest("В первом", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);
        var other = await _handler.Handle(
            new CreateTaskRequest("Во втором", null, TaskItemPriority.Low, null, otherProject.Id),
            CancellationToken.None);

        // В каждом проекте свой счётчик, не общий
        Assert.Equal(1, other!.SortOrder);
    }

    [Fact]
    public async Task Handle_trims_title_and_description()
    {
        var dto = await _handler.Handle(
            new CreateTaskRequest("  Задача  ", "  Описание  ", TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Equal("Задача", dto!.Title);
        Assert.Equal("Описание", dto.Description);
    }

    [Fact]
    public async Task Handle_handles_null_description()
    {
        var dto = await _handler.Handle(
            new CreateTaskRequest("Задача", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Null(dto!.Description);
    }

    [Fact]
    public async Task Handle_invalidates_task_cache_for_project()
    {
        await _handler.Handle(
            new CreateTaskRequest("Задача", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Contains($"tasks:project={_projectId}:status=any", _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_invalidates_projects_cache_because_task_count_changes()
    {
        await _handler.Handle(
            new CreateTaskRequest("Задача", null, TaskItemPriority.Low, null, _projectId),
            CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
    }
}