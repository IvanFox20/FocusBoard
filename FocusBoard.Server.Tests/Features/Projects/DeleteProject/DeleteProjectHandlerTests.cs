using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Projects.DeleteProject;

public class DeleteProjectHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteProjectHandler _handler;

    public DeleteProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteProjectHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_false_when_project_not_found()
    {
        var result = await _handler.Handle(999, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Handle_deletes_project()
    {
        var project = new Project { Name = "Удалить", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(project.Id, CancellationToken.None);

        Assert.True(result);
        Assert.Null(await _testDb.Db.Projects.FindAsync(project.Id));
    }

    [Fact]
    public async Task Handle_cascades_task_deletion()
    {
        var project = new Project { Name = "С задачами", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        _testDb.Db.Tasks.AddRange(
            new TaskItem { Title = "1", ProjectId = project.Id },
            new TaskItem { Title = "2", ProjectId = project.Id });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(project.Id, CancellationToken.None);

        var remaining = await _testDb.Db.Tasks.CountAsync();
        Assert.Equal(0, remaining);
    }

    [Fact]
    public async Task Handle_invalidates_project_and_task_caches()
    {
        var project = new Project { Name = "Проект", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(project.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectById(project.Id), _cache.RemovedKeys);

        // Каскадно удалённые задачи тоже должны инвалидировать свои ключи
        var expectedTaskKeys = CacheKeys.AllTaskKeysForProject(project.Id);
        foreach (var key in expectedTaskKeys)
            Assert.Contains(key, _cache.RemovedKeys);
    }
}