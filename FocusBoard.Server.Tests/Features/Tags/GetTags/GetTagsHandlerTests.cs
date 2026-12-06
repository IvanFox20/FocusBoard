using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Tags.GetTags;

public class GetTagsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetTagsHandler _handler;
    private readonly int _projectAId;
    private readonly int _projectBId;

    public GetTagsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetTagsHandler(_testDb.Db, _cache);

        var a = new Project { Name = "A", Color = "#111111" };
        var b = new Project { Name = "B", Color = "#222222" };
        _testDb.Db.Projects.AddRange(a, b);
        _testDb.Db.SaveChanges();
        _projectAId = a.Id;
        _projectBId = b.Id;

        var globalTag = new Tag { Name = "Global", Color = "#000", IsGlobal = true };

        var tagA = new Tag { Name = "InA", Color = "#000" };
        tagA.Projects.Add(a);

        var tagB = new Tag { Name = "InB", Color = "#000" };
        tagB.Projects.Add(b);

        var tagAB = new Tag { Name = "InAB", Color = "#000" };
        tagAB.Projects.AddRange(new[] { a, b });

        var emptyTag = new Tag { Name = "Empty", Color = "#000" };

        _testDb.Db.Tags.AddRange(globalTag, tagA, tagB, tagAB, emptyTag);
        _testDb.Db.SaveChanges();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_all_returns_everything_including_empty()
    {
        var result = await _handler.Handle(null, all: true, CancellationToken.None);

        Assert.Equal(5, result.Count);
        Assert.Contains(result, t => t.Name == "Global");
        Assert.Contains(result, t => t.Name == "InA");
        Assert.Contains(result, t => t.Name == "InB");
        Assert.Contains(result, t => t.Name == "InAB");
        Assert.Contains(result, t => t.Name == "Empty");
    }

    [Fact]
    public async Task Handle_project_A_returns_global_and_project_tags()
    {
        var result = await _handler.Handle(_projectAId, all: false, CancellationToken.None);

        Assert.Equal(3, result.Count);   // Global, InA, InAB
        Assert.Contains(result, t => t.Name == "Global");
        Assert.Contains(result, t => t.Name == "InA");
        Assert.Contains(result, t => t.Name == "InAB");
        Assert.DoesNotContain(result, t => t.Name == "InB");
        Assert.DoesNotContain(result, t => t.Name == "Empty");
    }

    [Fact]
    public async Task Handle_project_B_returns_global_and_project_tags()
    {
        var result = await _handler.Handle(_projectBId, all: false, CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.Contains(result, t => t.Name == "Global");
        Assert.Contains(result, t => t.Name == "InB");
        Assert.Contains(result, t => t.Name == "InAB");
        Assert.DoesNotContain(result, t => t.Name == "InA");
        Assert.DoesNotContain(result, t => t.Name == "Empty");
    }

    [Fact]
    public async Task Handle_null_project_returns_only_global_tags()
    {
        var result = await _handler.Handle(null, all: false, CancellationToken.None);

        var single = Assert.Single(result);
        Assert.Equal("Global", single.Name);
        Assert.True(single.IsGlobal);
    }

    [Fact]
    public async Task Handle_returns_empty_list_when_no_matching_tags()
    {
        // Проект без тегов
        var project = new Project { Name = "Empty", Color = "#333" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(project.Id, all: false, CancellationToken.None);

        // Только глобальный тег
        Assert.Single(result);
        Assert.Equal("Global", result[0].Name);
    }

    [Fact]
    public async Task Handle_returns_project_ids_for_each_tag()
    {
        var result = await _handler.Handle(null, all: true, CancellationToken.None);

        var globalTag = result.Single(t => t.Name == "Global");
        var tagA = result.Single(t => t.Name == "InA");
        var tagAB = result.Single(t => t.Name == "InAB");
        var emptyTag = result.Single(t => t.Name == "Empty");

        Assert.Empty(globalTag.ProjectIds);
        Assert.Single(tagA.ProjectIds);
        Assert.Equal(2, tagAB.ProjectIds.Count);
        Assert.Empty(emptyTag.ProjectIds);
    }

    [Fact]
    public async Task Handle_orders_global_tags_first()
    {
        var result = await _handler.Handle(_projectAId, all: false, CancellationToken.None);

        Assert.Equal("Global", result[0].Name);   // глобальный всегда первым
    }
}