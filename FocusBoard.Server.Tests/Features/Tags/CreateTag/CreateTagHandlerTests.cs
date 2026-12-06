using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tags.CreateTag;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tags.CreateTag;

public class CreateTagHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateTagHandler _handler;

    public CreateTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateTagHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_creates_global_tag()
    {
        var dto = await _handler.Handle(
            new CreateTagRequest("Работа", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.True(dto.IsGlobal);
        Assert.Empty(dto.ProjectIds);
        Assert.Equal("Работа", dto.Name);
    }

    [Fact]
    public async Task Handle_creates_tag_bound_to_one_project()
    {
        var project = new Project { Name = "Универ", Color = "#22c55e" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new CreateTagRequest("Учёба", "#3b82f6", false, new List<int> { project.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.False(dto.IsGlobal);
        var single = Assert.Single(dto.ProjectIds);
        Assert.Equal(project.Id, single);
    }

    [Fact]
    public async Task Handle_creates_tag_bound_to_multiple_projects()
    {
        var p1 = new Project { Name = "A", Color = "#111111" };
        var p2 = new Project { Name = "B", Color = "#222222" };
        var p3 = new Project { Name = "C", Color = "#333333" };
        _testDb.Db.Projects.AddRange(p1, p2, p3);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new CreateTagRequest("Общий", "#aabbcc", false,
                new List<int> { p1.Id, p2.Id, p3.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(3, dto.ProjectIds.Count);
        Assert.Contains(p1.Id, dto.ProjectIds);
        Assert.Contains(p2.Id, dto.ProjectIds);
        Assert.Contains(p3.Id, dto.ProjectIds);
    }

    [Fact]
    public async Task Handle_creates_empty_tag_without_projects()
    {
        var dto = await _handler.Handle(
            new CreateTagRequest("Без проекта", "#9ca3af", false, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.False(dto.IsGlobal);
        Assert.Empty(dto.ProjectIds);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_name()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "Работа", Color = "#6366f1" });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new CreateTagRequest("Работа", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_name_case_after_trim()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "Работа", Color = "#6366f1" });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new CreateTagRequest("  Работа  ", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_null_when_project_does_not_exist()
    {
        var dto = await _handler.Handle(
            new CreateTagRequest("Test", "#6366f1", false, new List<int> { 99999 }),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_ignores_projects_when_is_global_true()
    {
        var project = new Project { Name = "A", Color = "#111111" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        // Передаём ProjectIds, но IsGlobal = true — проекты должны игнорироваться
        var dto = await _handler.Handle(
            new CreateTagRequest("Global", "#6366f1", true, new List<int> { project.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.True(dto.IsGlobal);
        Assert.Empty(dto.ProjectIds);
    }

    [Fact]
    public async Task Handle_invalidates_tags_cache()
    {
        await _handler.Handle(
            new CreateTagRequest("Работа", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_trims_whitespace_in_name()
    {
        var dto = await _handler.Handle(
            new CreateTagRequest("  Работа  ", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("Работа", dto.Name);
    }
}