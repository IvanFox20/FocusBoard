using FocusBoard.Server.Features.Tags.CreateTag;
using FocusBoard.Server.Features.Tags.DeleteTag;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Features.Tags.UpdateTag;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Isolation;

public class TagsIsolationTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateTagHandler _create;
    private readonly GetTagsHandler _get;
    private readonly UpdateTagHandler _update;
    private readonly DeleteTagHandler _delete;
    private readonly int _aliceId;
    private readonly int _bobId;

    public TagsIsolationTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();

        _create = new CreateTagHandler(_testDb.Db, _cache);
        _get = new GetTagsHandler(_testDb.Db, _cache);
        _update = new UpdateTagHandler(_testDb.Db, _cache);
        _delete = new DeleteTagHandler(_testDb.Db, _cache);

        _aliceId = _testDb.CreateUserAsync("alice@test.com").GetAwaiter().GetResult();
        _bobId = _testDb.CreateUserAsync("bob@test.com").GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task GetTags_returns_only_current_users_tags()
    {
        await _create.Handle(_aliceId,
            new CreateTagRequest("Alice Tag", "#ff0000", true, new List<int>()),
            CancellationToken.None);
        await _create.Handle(_bobId,
            new CreateTagRequest("Bob Tag", "#00ff00", true, new List<int>()),
            CancellationToken.None);

        var aliceTags = await _get.Handle(_aliceId, null, true, CancellationToken.None);
        var bobTags = await _get.Handle(_bobId, null, true, CancellationToken.None);

        var aliceSingle = Assert.Single(aliceTags);
        Assert.Equal("Alice Tag", aliceSingle.Name);

        var bobSingle = Assert.Single(bobTags);
        Assert.Equal("Bob Tag", bobSingle.Name);
    }

    [Fact]
    public async Task Same_tag_name_allowed_for_different_users()
    {
        var aliceTag = await _create.Handle(_aliceId,
            new CreateTagRequest("Work", "#ff0000", true, new List<int>()),
            CancellationToken.None);
        var bobTag = await _create.Handle(_bobId,
            new CreateTagRequest("Work", "#00ff00", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(aliceTag);
        Assert.NotNull(bobTag);
        Assert.NotEqual(aliceTag!.Id, bobTag!.Id);
    }

    [Fact]
    public async Task UpdateTag_returns_null_for_other_users_tag()
    {
        var aliceTag = await _create.Handle(_aliceId,
            new CreateTagRequest("Work", "#ff0000", true, new List<int>()),
            CancellationToken.None);

        var result = await _update.Handle(_bobId, aliceTag!.Id,
            new UpdateTagRequest("Hacked", "#000000", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteTag_returns_false_for_other_users_tag()
    {
        var aliceTag = await _create.Handle(_aliceId,
            new CreateTagRequest("Work", "#ff0000", true, new List<int>()),
            CancellationToken.None);

        var deleted = await _delete.Handle(_bobId, aliceTag!.Id, CancellationToken.None);

        Assert.False(deleted);
        Assert.NotNull(await _testDb.Db.Tags.FindAsync(aliceTag.Id));
    }
}