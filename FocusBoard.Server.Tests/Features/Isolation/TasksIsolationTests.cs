using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Features.Tasks.UpdateTask;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Isolation;

public class TasksIsolationTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateProjectHandler _createProject;
    private readonly CreateTaskHandler _createTask;
    private readonly GetTasksHandler _getTasks;
    private readonly UpdateTaskHandler _updateTask;
    private readonly int _aliceId;
    private readonly int _bobId;
    private readonly int _aliceProjectId;

    public TasksIsolationTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();

        _createProject = new CreateProjectHandler(_testDb.Db, _cache);
        _createTask = new CreateTaskHandler(_testDb.Db, _cache);
        _getTasks = new GetTasksHandler(_testDb.Db, _cache);
        _updateTask = new UpdateTaskHandler(_testDb.Db, _cache);

        _aliceId = _testDb.CreateUserAsync("alice@test.com").GetAwaiter().GetResult();
        _bobId = _testDb.CreateUserAsync("bob@test.com").GetAwaiter().GetResult();

        var project = _createProject.Handle(_aliceId,
            new CreateProjectRequest("Alice P", "#ff0000"), CancellationToken.None)
            .GetAwaiter().GetResult();
        _aliceProjectId = project.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task CreateTask_returns_null_for_other_users_project()
    {
        var result = await _createTask.Handle(_bobId,
            new CreateTaskRequest("Hack", null, TaskItemPriority.Low, null,
                _aliceProjectId, new List<int>()),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetTasks_returns_only_current_users_tasks()
    {
        await _createTask.Handle(_aliceId,
            new CreateTaskRequest("Alice Task", null, TaskItemPriority.Low, null,
                _aliceProjectId, new List<int>()),
            CancellationToken.None);

        var aliceTasks = await _getTasks.Handle(_aliceId,
            new GetTasksRequest(null, null), CancellationToken.None);
        var bobTasks = await _getTasks.Handle(_bobId,
            new GetTasksRequest(null, null), CancellationToken.None);

        Assert.Single(aliceTasks);
        Assert.Empty(bobTasks);
    }

    [Fact]
    public async Task UpdateTask_returns_null_for_other_users_task()
    {
        var aliceTask = await _createTask.Handle(_aliceId,
            new CreateTaskRequest("Alice Task", null, TaskItemPriority.Low, null,
                _aliceProjectId, new List<int>()),
            CancellationToken.None);

        var result = await _updateTask.Handle(_bobId, aliceTask!.Id,
            new UpdateTaskRequest("Hacked", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);

        Assert.Null(result);
    }
}