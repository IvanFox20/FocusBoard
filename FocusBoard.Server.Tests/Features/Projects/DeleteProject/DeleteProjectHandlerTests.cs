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

    [Fact]
    public async Task Handle_does_not_delete_tags_bound_to_project()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);

        var tag = new Tag { Name = "T", Color = "#000" };
        tag.Projects.Add(project);
        _testDb.Db.Tags.Add(tag);

        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync();

        Assert.Equal("T", saved.Name);
        Assert.False(saved.IsGlobal);
        Assert.Empty(saved.Projects);   // стал «пустым»
    }

    [Fact]
    public async Task Handle_keeps_tag_shared_with_other_projects()
    {
        var p1 = new Project { Name = "A", Color = "#000" };
        var p2 = new Project { Name = "B", Color = "#111" };
        _testDb.Db.Projects.AddRange(p1, p2);

        var tag = new Tag { Name = "T", Color = "#000" };
        tag.Projects.AddRange(new[] { p1, p2 });
        _testDb.Db.Tags.Add(tag);

        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(p1.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync();

        Assert.Single(saved.Projects);
        Assert.Equal(p2.Id, saved.Projects[0].Id);
    }

    [Fact]
    public async Task Handle_invalidates_tags_cache()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(project.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_does_not_delete_global_tags()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);

        var globalTag = new Tag { Name = "Global", Color = "#000", IsGlobal = true };
        _testDb.Db.Tags.Add(globalTag);

        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags.FirstAsync();
        Assert.Equal("Global", saved.Name);
        Assert.True(saved.IsGlobal);
    }
}