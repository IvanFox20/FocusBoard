using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Tasks.GetTasks;

public class GetTasksHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetTasksHandler _handler;
    private readonly int _projectAId;
    private readonly int _projectBId;

    public GetTasksHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetTasksHandler(_testDb.Db, _cache);

        var pA = new Project { Name = "A", Color = "#111111" };
        var pB = new Project { Name = "B", Color = "#222222" };
        _testDb.Db.Projects.AddRange(pA, pB);
        _testDb.Db.SaveChanges();
        _projectAId = pA.Id;
        _projectBId = pB.Id;

        _testDb.Db.Tasks.AddRange(
            new TaskItem
            {
                Title = "A-Todo",
                ProjectId = _projectAId,
                Status = TaskItemStatus.Todo,
                SortOrder = 1
            },
            new TaskItem
            {
                Title = "A-Done",
                ProjectId = _projectAId,
                Status = TaskItemStatus.Done,
                SortOrder = 2
            },
            new TaskItem
            {
                Title = "B-Todo",
                ProjectId = _projectBId,
                Status = TaskItemStatus.Todo,
                SortOrder = 1
            });
        _testDb.Db.SaveChanges();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_all_tasks_without_filters()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(null, null), CancellationToken.None);

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task Handle_filters_by_project_id()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(_projectAId, null), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Equal(_projectAId, t.ProjectId));
    }

    [Fact]
    public async Task Handle_filters_by_status()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(null, TaskItemStatus.Done), CancellationToken.None);

        var single = Assert.Single(result);
        Assert.Equal("A-Done", single.Title);
    }

    [Fact]
    public async Task Handle_filters_by_project_and_status_together()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(_projectAId, TaskItemStatus.Todo), CancellationToken.None);

        var single = Assert.Single(result);
        Assert.Equal("A-Todo", single.Title);
    }

    [Fact]
    public async Task Handle_returns_empty_list_when_no_matches()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(_projectBId, TaskItemStatus.Done), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_orders_by_sort_order()
    {
        var result = await _handler.Handle(
            new GetTasksRequest(_projectAId, null), CancellationToken.None);

        Assert.Equal(new[] { "A-Todo", "A-Done" }, result.Select(t => t.Title).ToArray());
    }
}