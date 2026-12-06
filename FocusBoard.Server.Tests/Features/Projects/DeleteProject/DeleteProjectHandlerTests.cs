using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Projects.DeleteProject;

public class DeleteProjectHandlerTagTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteProjectHandler _handler;

    public DeleteProjectHandlerTagTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteProjectHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_does_not_delete_tag_bound_only_to_project_but_makes_it_empty()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);

        var tag = new Tag { Name = "T", Color = "#000" };
        tag.Projects.Add(project);
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;

        await _handler.Handle(project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync(t => t.Id == tagId);

        Assert.Equal("T", saved.Name);
        Assert.False(saved.IsGlobal);
        Assert.Empty(saved.Projects);   // стал «пустым»
    }

    [Fact]
    public async Task Handle_keeps_tag_bound_to_other_projects()
    {
        var p1 = new Project { Name = "A", Color = "#000" };
        var p2 = new Project { Name = "B", Color = "#111" };
        _testDb.Db.Projects.AddRange(p1, p2);

        var tag = new Tag { Name = "T", Color = "#000" };
        tag.Projects.AddRange(new[] { p1, p2 });
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;
        var p2Id = p2.Id;

        await _handler.Handle(p1.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync(t => t.Id == tagId);

        var single = Assert.Single(saved.Projects);
        Assert.Equal(p2Id, single.Id);
    }

    [Fact]
    public async Task Handle_does_not_touch_global_tags()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);

        var globalTag = new Tag { Name = "Global", Color = "#000", IsGlobal = true };
        _testDb.Db.Tags.Add(globalTag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = globalTag.Id;

        await _handler.Handle(project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags.FindAsync(tagId);
        Assert.NotNull(saved);
        Assert.True(saved!.IsGlobal);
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
}