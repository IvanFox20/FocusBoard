using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Tasks.CreateTask;

public class CreateTaskTagTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateTaskHandler _handler;
    private readonly int _projectAId;
    private readonly int _projectBId;
    private readonly int _globalTagId;
    private readonly int _tagAId;
    private readonly int _tagBId;
    private readonly int _emptyTagId;

    public CreateTaskTagTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateTaskHandler(_testDb.Db, _cache);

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

    [Fact]
    public async Task Handle_accepts_global_tag()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _globalTagId }),
            CancellationToken.None);

        Assert.NotNull(result);
        var single = Assert.Single(result.Tags);
        Assert.Equal("Global", single.Name);
    }

    [Fact]
    public async Task Handle_accepts_tag_bound_to_project()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _tagAId }),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result.Tags);
    }

    [Fact]
    public async Task Handle_accepts_multiple_tags()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _globalTagId, _tagAId }),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.Tags.Count);
    }

    [Fact]
    public async Task Handle_rejects_tag_bound_to_other_project()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _tagBId }),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_rejects_empty_tag()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _emptyTagId }),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_rejects_non_existent_tag()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { 99999 }),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_rejects_partially_invalid_tags()
    {
        // Один валидный + один из чужого проекта → reject
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _globalTagId, _tagBId }),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_accepts_empty_tag_list()
    {
        var result = await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int>()),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.Tags);
    }

    [Fact]
    public async Task Handle_persists_tags_to_join_table()
    {
        await _handler.Handle(
            new CreateTaskRequest("Task", null, TaskItemPriority.Low, null,
                _projectAId, new List<int> { _globalTagId, _tagAId }),
            CancellationToken.None);

        var savedTask = await _testDb.Db.Tasks
            .Include(t => t.Tags)
            .FirstAsync();

        Assert.Equal(2, savedTask.Tags.Count);
    }
}