using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace FocusBoard.Server.Tests.Features.Tasks.GetTasks;

public class GetTasksHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetTasksHandler _handler;
    private readonly int _userId;
    private readonly int _projectAId;
    private readonly int _projectBId;

    public GetTasksHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetTasksHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var pA = new Project { Name = "A", Color = "#111", UserId = _userId };
        var pB = new Project { Name = "B", Color = "#222", UserId = _userId };
        _testDb.Db.Projects.AddRange(pA, pB);
        _testDb.Db.SaveChanges();
        _projectAId = pA.Id;
        _projectBId = pB.Id;

        _testDb.Db.Tasks.AddRange(
            new TaskItem { Title = "A-Todo", ProjectId = _projectAId, Status = TaskItemStatus.Todo, SortOrder = 1 },
            new TaskItem { Title = "A-Done", ProjectId = _projectAId, Status = TaskItemStatus.Done, SortOrder = 2 },
            new TaskItem { Title = "B-Todo", ProjectId = _projectBId, Status = TaskItemStatus.Todo, SortOrder = 1 });
        _testDb.Db.SaveChanges();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_all_tasks_without_filters()
    {
        var result = await _handler.Handle(_userId,
            new GetTasksRequest(null, null), CancellationToken.None);
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task Handle_filters_by_project()
    {
        var result = await _handler.Handle(_userId,
            new GetTasksRequest(_projectAId, null), CancellationToken.None);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task Handle_filters_by_status()
    {
        var result = await _handler.Handle(_userId,
            new GetTasksRequest(null, TaskItemStatus.Done), CancellationToken.None);
        Assert.Single(result);
        Assert.Equal("A-Done", result[0].Title);
    }

    [Fact]
    public async Task Handle_filters_by_both()
    {
        var result = await _handler.Handle(_userId,
            new GetTasksRequest(_projectAId, TaskItemStatus.Todo), CancellationToken.None);
        Assert.Single(result);
        Assert.Equal("A-Todo", result[0].Title);
    }

    [Fact]
    public async Task Handle_returns_empty_for_empty_filter_result()
    {
        var result = await _handler.Handle(_userId,
            new GetTasksRequest(_projectBId, TaskItemStatus.Done), CancellationToken.None);
        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_returns_only_current_users_tasks()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        var result = await _handler.Handle(otherUserId,
            new GetTasksRequest(null, null), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_returns_tags_for_each_task()
    {
        var tag = new Tag { Name = "T", Color = "#000", IsGlobal = true, UserId = _userId };
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();

        var task = await _testDb.Db.Tasks.FirstAsync(t => t.Title == "A-Todo");
        task.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(_userId,
            new GetTasksRequest(_projectAId, null), CancellationToken.None);

        var taskWithTag = result.Single(t => t.Id == task.Id);
        Assert.Single(taskWithTag.Tags);
    }
}