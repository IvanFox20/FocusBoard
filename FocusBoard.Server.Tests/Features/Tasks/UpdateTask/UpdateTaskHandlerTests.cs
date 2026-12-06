using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.UpdateTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.UpdateTask;

public class UpdateTaskTagTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateTaskHandler _handler;
    private readonly int _projectAId;
    private readonly int _projectBId;
    private readonly int _globalTagId;
    private readonly int _tagAId;
    private readonly int _tagBId;
    private readonly int _emptyTagId;

    public UpdateTaskTagTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateTaskHandler(_testDb.Db, _cache);

        var a = new Project { Name = "A", Color = "#111" };
        var b = new Project { Name = "B", Color = "#222" };
        _testDb.Db.Projects.AddRange(a, b);
        _testDb.Db.SaveChanges();
        _projectAId = a.Id;
        _projectBId = b.Id;

        var globalTag = new Tag { Name = "Global", Color = "#000", IsGlobal = true };
        var tagA = new Tag { Name = "InA", Color = "#000" };
        tagA.Projects.Add(a);
        var tagB = new Tag { Name = "InB", Color = "#000" };
        tagB.Projects.Add(b);
        var emptyTag = new Tag { Name = "Empty", Color = "#000" };

        _testDb.Db.Tags.AddRange(globalTag, tagA, tagB, emptyTag);
        _testDb.Db.SaveChanges();

        _globalTagId = globalTag.Id;
        _tagAId = tagA.Id;
        _tagBId = tagB.Id;
        _emptyTagId = emptyTag.Id;
    }

    public void Dispose() => _testDb.Dispose();

    private async Task<int> SeedTask(int projectId, params int[] tagIds)
    {
        var tags = await _testDb.Db.Tags
            .Where(t => tagIds.Contains(t.Id))
            .ToListAsync();

        var task = new TaskItem
        {
            Title = "Task",
            ProjectId = projectId,
            SortOrder = 1,
            Tags = tags
        };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();
        return task.Id;
    }

    [Fact]
    public async Task Handle_adds_new_tag()
    {
        var taskId = await SeedTask(_projectAId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _globalTagId }),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Single(dto.Tags);
    }

    [Fact]
    public async Task Handle_removes_tags_not_in_request()
    {
        var taskId = await SeedTask(_projectAId, _globalTagId, _tagAId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _globalTagId }),
            CancellationToken.None);

        Assert.NotNull(dto);
        var single = Assert.Single(dto.Tags);
        Assert.Equal("Global", single.Name);
    }

    [Fact]
    public async Task Handle_replaces_tag_set_completely()
    {
        var taskId = await SeedTask(_projectAId, _globalTagId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _tagAId }),
            CancellationToken.None);

        Assert.NotNull(dto);
        var single = Assert.Single(dto.Tags);
        Assert.Equal("InA", single.Name);
    }

    [Fact]
    public async Task Handle_clears_all_tags_with_empty_list()
    {
        var taskId = await SeedTask(_projectAId, _globalTagId, _tagAId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Empty(dto.Tags);
    }

    [Fact]
    public async Task Handle_rejects_tag_from_other_project()
    {
        var taskId = await SeedTask(_projectAId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _tagBId }),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_rejects_empty_tag()
    {
        var taskId = await SeedTask(_projectAId);

        var dto = await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Task", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _emptyTagId }),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_does_not_modify_task_on_invalid_tags()
    {
        var taskId = await SeedTask(_projectAId, _tagAId);

        await _handler.Handle(
            taskId,
            new UpdateTaskRequest("Changed", null, TaskItemPriority.Low,
                TaskItemStatus.Todo, null, 1, new List<int> { _tagBId }),
            CancellationToken.None);

        var saved = await _testDb.Db.Tasks
            .Include(t => t.Tags)
            .FirstAsync(t => t.Id == taskId);

        Assert.Equal("Task", saved.Title);   // не изменилось
        Assert.Single(saved.Tags);           // тег остался прежним
        Assert.Equal("InA", saved.Tags[0].Name);
    }
}