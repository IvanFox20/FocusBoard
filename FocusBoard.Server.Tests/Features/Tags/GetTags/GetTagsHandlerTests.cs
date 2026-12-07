using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Tags.GetTags;

public class GetTagsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetTagsHandler _handler;
    private readonly int _userId;
    private readonly int _projectAId;
    private readonly int _projectBId;

    public GetTagsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetTagsHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var a = new Project { Name = "A", Color = "#111", UserId = _userId };
        var b = new Project { Name = "B", Color = "#222", UserId = _userId };
        _testDb.Db.Projects.AddRange(a, b);
        _testDb.Db.SaveChanges();
        _projectAId = a.Id;
        _projectBId = b.Id;

        var global = new Tag { Name = "Global", Color = "#000", IsGlobal = true, UserId = _userId };

        var tagA = new Tag { Name = "InA", Color = "#000", UserId = _userId };
        tagA.Projects.Add(a);

        var tagB = new Tag { Name = "InB", Color = "#000", UserId = _userId };
        tagB.Projects.Add(b);

        var tagAB = new Tag { Name = "InAB", Color = "#000", UserId = _userId };
        tagAB.Projects.AddRange(new[] { a, b });

        var empty = new Tag { Name = "Empty", Color = "#000", UserId = _userId };

        _testDb.Db.Tags.AddRange(global, tagA, tagB, tagAB, empty);
        _testDb.Db.SaveChanges();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_all_returns_all_current_users_tags()
    {
        var result = await _handler.Handle(_userId, null, all: true, CancellationToken.None);
        Assert.Equal(5, result.Count);
    }

    [Fact]
    public async Task Handle_projectA_returns_global_and_project_tags()
    {
        var result = await _handler.Handle(_userId, _projectAId, all: false, CancellationToken.None);
        Assert.Equal(3, result.Count);
        Assert.Contains(result, t => t.Name == "Global");
        Assert.Contains(result, t => t.Name == "InA");
        Assert.Contains(result, t => t.Name == "InAB");
        Assert.DoesNotContain(result, t => t.Name == "InB");
        Assert.DoesNotContain(result, t => t.Name == "Empty");
    }

    [Fact]
    public async Task Handle_null_project_returns_only_global_tags()
    {
        var result = await _handler.Handle(_userId, null, all: false, CancellationToken.None);
        Assert.Single(result);
        Assert.True(result[0].IsGlobal);
    }

    [Fact]
    public async Task Handle_does_not_return_other_users_tags()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        _testDb.Db.Tags.Add(new Tag
        {
            Name = "Theirs",
            Color = "#000",
            IsGlobal = true,
            UserId = otherUserId
        });
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(_userId, null, all: true, CancellationToken.None);
        Assert.DoesNotContain(result, t => t.Name == "Theirs");
    }

    [Fact]
    public async Task Handle_orders_global_first()
    {
        var result = await _handler.Handle(_userId, _projectAId, all: false, CancellationToken.None);
        Assert.Equal("Global", result[0].Name);
    }
}