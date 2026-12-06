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

    public DeleteTagHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteTagHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_false_when_tag_not_found()
    {
        var deleted = await _handler.Handle(99999, CancellationToken.None);
        Assert.False(deleted);
    }

    [Fact]
    public async Task Handle_deletes_global_tag()
    {
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        var deleted = await _handler.Handle(tagId, CancellationToken.None);

        Assert.True(deleted);
        Assert.Null(await _testDb.Db.Tags.FindAsync(tagId));
    }

    [Fact]
    public async Task Handle_deletes_project_bound_tag_and_join_records()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);

        var tag = new Tag { Name = "T", Color = "#000" };
        tag.Projects.Add(project);
        _testDb.Db.Tags.Add(tag);

        await _testDb.Db.SaveChangesAsync();
        var tagId = tag.Id;

        await _handler.Handle(tagId, CancellationToken.None);

        Assert.Null(await _testDb.Db.Tags.FindAsync(tagId));
        // Проект остался
        Assert.NotNull(await _testDb.Db.Projects.FindAsync(project.Id));
    }

    [Fact]
    public async Task Handle_removes_tag_from_tasks()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var tag = new Tag { Name = "T", Color = "#000", IsGlobal = true };
        _testDb.Db.Tags.Add(tag);
        await _testDb.Db.SaveChangesAsync();

        var task = new TaskItem
        {
            Title = "Task",
            ProjectId = project.Id,
            SortOrder = 1
        };
        task.Tags.Add(tag);
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        var tagId = tag.Id;
        var taskId = task.Id;

        var deleted = await _handler.Handle(tagId, CancellationToken.None);

        Assert.True(deleted);

        Assert.Null(await _testDb.Db.Tags.FindAsync(tagId));

        var savedTask = await _testDb.Db.Tasks
            .Include(t => t.Tags)
            .FirstAsync(t => t.Id == taskId);

        Assert.Empty(savedTask.Tags);
    }

    [Fact]
    public async Task Handle_invalidates_tags_and_task_caches()
    {
        var project = new Project { Name = "A", Color = "#000" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.Tags.Add(new Tag { Name = "T", Color = "#000", IsGlobal = true });
        await _testDb.Db.SaveChangesAsync();
        var tagId = (await _testDb.Db.Tags.FirstAsync()).Id;

        await _handler.Handle(tagId, CancellationToken.None);

        Assert.Contains(CacheKeys.TagsAll, _cache.RemovedKeys);
        Assert.Contains($"tasks:project={project.Id}:status=any", _cache.RemovedKeys);
    }
}