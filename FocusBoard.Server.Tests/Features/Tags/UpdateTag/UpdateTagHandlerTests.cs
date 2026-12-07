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
    private readonly int _userId;

    public UpdateTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateTagHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_not_found()
    {
        var dto = await _handler.Handle(_userId, 99999,
            new UpdateTagRequest("T", "#6366f1", true, new List<int>()),
            CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_null_for_other_users_tag()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(otherUserId, tagId,
            new UpdateTagRequest("Hacked", "#000", true, new List<int>()),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_updates_name_and_color()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "Старое", Color = "#111", UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(_userId, tagId,
            new UpdateTagRequest("Новое", "#22c55e", true, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("Новое", dto.Name);
    }

    [Fact]
    public async Task Handle_converts_global_to_project_bound()
    {
        var project = new Project { Name = "A", Color = "#000", UserId = _userId };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#6366f1", IsGlobal = true, UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(_userId, tagId,
            new UpdateTagRequest("T", "#6366f1", false, new List<int> { project.Id }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.False(dto.IsGlobal);
        Assert.Single(dto.ProjectIds);
    }

    [Fact]
    public async Task Handle_returns_null_when_project_belongs_to_other_user()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        var otherProject = new Project { Name = "P", Color = "#000", UserId = otherUserId };
        _testDb.Db.Projects.Add(otherProject);
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var dto = await _handler.Handle(_userId, tagId,
            new UpdateTagRequest("T", "#000", false, new List<int> { otherProject.Id }),
            CancellationToken.None);

        Assert.Null(dto);
    }
}