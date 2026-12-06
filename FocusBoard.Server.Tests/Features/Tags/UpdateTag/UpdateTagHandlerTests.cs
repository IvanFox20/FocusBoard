using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tags.UpdateTag;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tags.UpdateTag;

public class UpdateTagHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateTagHandler _handler;

    public UpdateTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateTagHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_tag_not_found()
    {
        var dto = await _handler.Handle(
            99999,
            new UpdateTagRequest("Test", "#6366f1", true, new List<int>()),
            CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_updates_name_and_color()
    {
        _testDb.Db.Tags.Add(new Tag
        {
            Name = "Старое",
            Color = "#111111",
            IsGlobal = true
        });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("Новое", "#22c55e", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("Новое", dto.Name);
        Assert.Equal("#22c55e", dto.Color);
    }

    [Fact]
    public async Task Handle_converts_global_to_project_bound()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.Tags.Add(new Tag
        {
            Name = "T",
            Color = "#6366f1",
            IsGlobal = true
        });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("T", "#6366f1", false, new List<int> { project.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.False(dto.IsGlobal);
        Assert.Single(dto.ProjectIds);
        Assert.Equal(project.Id, dto.ProjectIds[0]);
    }

    [Fact]
    public async Task Handle_converts_project_bound_to_global_and_clears_projects()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);
        var tag = new Tag { Name = "T", Color = "#6366f1" };
        tag.Projects.Add(project);
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("T", "#6366f1", true, new List<int> { project.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.True(dto.IsGlobal);
        Assert.Empty(dto.ProjectIds);

        var saved = await _testDb.Db.Tags
            .Include(t => t.Projects)
            .FirstAsync(t => t.Id == tagId);
        Assert.Empty(saved.Projects);
    }

    [Fact]
    public async Task Handle_changes_project_binding()
    {
        var p1 = new Project { Name = "A", Color = "#000" };
        var p2 = new Project { Name = "B", Color = "#111" };
        _testDb.Db.Projects.AddRange(p1, p2);

        var tag = new Tag { Name = "T", Color = "#6366f1" };
        tag.Projects.Add(p1);
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("T", "#6366f1", false, new List<int> { p2.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        var single = Assert.Single(dto.ProjectIds);
        Assert.Equal(p2.Id, single);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_name()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "Existing", Color = "#000", IsGlobal = true });
        _testDb.Db.Tags.Add(new Tag { Name = "Mine", Color = "#111", IsGlobal = true });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync(t => t.Name == "Mine")).Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("Existing", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_allows_same_name_as_itself()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(
            tagId,
            new UpdateTagRequest("T", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("#aabbcc", dto.Color);
    }

    [Fact]
    public async Task Handle_invalidates_tags_cache()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        await _handler.Handle(
            tagId,
            new UpdateTagRequest("T", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll, _cache.RemovedKeys);
    }
}