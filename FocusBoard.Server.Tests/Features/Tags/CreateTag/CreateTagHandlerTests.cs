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
    private readonly int _userId;

    public CreateTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateTagHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_creates_global_tag_bound_to_current_user()
    {
        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("Работа", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.True(dto.IsGlobal);
        Assert.Empty(dto.ProjectIds);

        var saved = await _testDb.Db.Tags.SingleAsync();
        Assert.Equal(_userId, saved.UserId);
    }

    [Fact]
    public async Task Handle_creates_tag_bound_to_multiple_projects()
    {
        var p1 = new Project { Name = "A", Color = "#111", UserId = _userId };
        var p2 = new Project { Name = "B", Color = "#222", UserId = _userId };
        _testDb.Db.Projects.AddRange(p1, p2);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("T", "#aabbcc", false, new List<int> { p1.Id, p2.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(2, dto.ProjectIds.Count);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_name_of_current_user()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "Работа", Color = "#6366f1", UserId = _userId });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("Работа", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_allows_same_name_for_different_users()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        _testDb.Db.Tags.Add(new Tag { Name = "Work", Color = "#000", UserId = otherUserId });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("Work", "#aabbcc", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
    }

    [Fact]
    public async Task Handle_returns_null_when_project_belongs_to_other_user()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        var otherProject = new Project { Name = "P", Color = "#000", UserId = otherUserId };
        _testDb.Db.Projects.Add(otherProject);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("T", "#6366f1", false, new List<int> { otherProject.Id }),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_ignores_projects_when_is_global()
    {
        var p = new Project { Name = "A", Color = "#111", UserId = _userId };
        _testDb.Db.Projects.Add(p);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new CreateTagRequest("G", "#6366f1", true, new List<int> { p.Id }),
            CancellationToken.None);

        Assert.True(dto!.IsGlobal);
        Assert.Empty(dto.ProjectIds);
    }

    [Fact]
    public async Task Handle_invalidates_tags_cache()
    {
        await _handler.Handle(_userId,
            new CreateTagRequest("T", "#6366f1", true, new List<int>()),
            CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll(_userId), _cache.RemovedKeys);
    }
}