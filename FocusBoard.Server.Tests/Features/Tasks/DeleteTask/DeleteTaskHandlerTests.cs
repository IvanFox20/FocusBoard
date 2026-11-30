using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Tasks.DeleteTask;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Tasks.DeleteTask;

public class DeleteTaskHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteTaskHandler _handler;
    private readonly int _projectId;

    public DeleteTaskHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteTaskHandler(_testDb.Db, _cache);

        var project = new Project { Name = "Проект", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();
        _projectId = project.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_false_when_task_not_found()
    {
        var result = await _handler.Handle(999, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Handle_deletes_task()
    {
        var task = new TaskItem { Title = "Удалить", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(task.Id, CancellationToken.None);

        Assert.True(result);
        Assert.Null(await _testDb.Db.Tasks.FindAsync(task.Id));
    }

    [Fact]
    public async Task Handle_does_not_delete_project()
    {
        var task = new TaskItem { Title = "Удалить", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(task.Id, CancellationToken.None);

        Assert.NotNull(await _testDb.Db.Projects.FindAsync(_projectId));
    }

    [Fact]
    public async Task Handle_invalidates_task_and_project_caches()
    {
        var task = new TaskItem { Title = "Удалить", ProjectId = _projectId, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(task.Id, CancellationToken.None);

        Assert.Contains($"tasks:project={_projectId}:status=any", _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
    }
}