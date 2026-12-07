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
    private readonly int _userId;

    public DeleteProjectHandlerTagTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteProjectHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_keeps_tag_bound_only_to_project_but_makes_it_empty()
    {
        var project = new Project { Name = "A", Color = "#000", UserId = _userId };
        _testDb.Db.Projects.Add(project);

        var tag = new Tag { Name = "T", Color = "#000", UserId = _userId };
        tag.Projects.Add(project);
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync(t => t.Id == tagId);
        Assert.Equal("T", saved.Name);
        Assert.False(saved.IsGlobal);
        Assert.Empty(saved.Projects);
    }

    [Fact]
    public async Task Handle_keeps_tag_shared_with_other_projects()
    {
        var p1 = new Project { Name = "A", Color = "#000", UserId = _userId };
        var p2 = new Project { Name = "B", Color = "#111", UserId = _userId };
        _testDb.Db.Projects.AddRange(p1, p2);

        var tag = new Tag { Name = "T", Color = "#000", UserId = _userId };
        tag.Projects.AddRange(new[] { p1, p2 });
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();

        var tagId = tag.Id;
        var p2Id = p2.Id;

        await _handler.Handle(_userId, p1.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync(t => t.Id == tagId);
        var single = Assert.Single(saved.Projects);
        Assert.Equal(p2Id, single.Id);
    }

    [Fact]
    public async Task Handle_does_not_touch_global_tags()
    {
        var project = new Project { Name = "A", Color = "#000", UserId = _userId };
        _testDb.Db.Projects.Add(project);

        var globalTag = new Tag { Name = "G", Color = "#000", IsGlobal = true, UserId = _userId };
        _testDb.Db.Tags.Add(globalTag);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        var saved = await _testDb.Db.Tags.FindAsync(globalTag.Id);
        Assert.NotNull(saved);
        Assert.True(saved!.IsGlobal);
    }
}