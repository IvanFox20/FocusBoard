using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tags.DeleteTag;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tags.DeleteTag;

public class DeleteTagHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteTagHandler _handler;
    private readonly int _userId;

    public DeleteTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteTagHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_false_when_not_found()
    {
        Assert.False(await _handler.Handle(_userId, 99999, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_false_for_other_users_tag()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        Assert.False(await _handler.Handle(otherUserId, tagId, CancellationToken.None));
        Assert.NotNull(await _testDb.Db.Tags.FindAsync(tagId));
    }

    [Fact]
    public async Task Handle_deletes_global_tag()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true, UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        Assert.True(await _handler.Handle(_userId, tagId, CancellationToken.None));
        Assert.Null(await _testDb.Db.Tags.FindAsync(tagId));
    }

    [Fact]
    public async Task Handle_removes_tag_from_tasks()
    {
        var project = new Project { Name = "A", Color = "#000", UserId = _userId };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var tag = new Tag { Name = "T", Color = "#000", IsGlobal = true, UserId = _userId };
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();

        var task = new TaskItem { Title = "Task", ProjectId = project.Id, SortOrder = 1 };
        task.Tags.Add(tag);
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        var tagId = tag.Id;
        var taskId = task.Id;

        await _handler.Handle(_userId, tagId, CancellationToken.None);

        Assert.Null(await _testDb.Db.Tags.FindAsync(tagId));

        var savedTask = await _testDb.Db.Tasks
            .Include(t => t.Tags)
            .FirstAsync(t => t.Id == taskId);
        Assert.Empty(savedTask.Tags);
    }

    [Fact]
    public async Task Handle_invalidates_caches()
    {
        var project = new Project { Name = "A", Color = "#000", UserId = _userId };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true, UserId = _userId });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        await _handler.Handle(_userId, tagId, CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll(_userId), _cache.RemovedKeys);
        Assert.Contains($"tasks:user={_userId}:project={project.Id}:status=any",
            _cache.RemovedKeys);
    }
}