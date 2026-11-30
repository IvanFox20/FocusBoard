using FocusBoard.Server.Features.Projects.GetProjects;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Projects.GetProjects;

public class GetProjectsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetProjectsHandler _handler;

    public GetProjectsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetProjectsHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_empty_list_when_no_projects()
    {
        var result = await _handler.Handle(CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_returns_project_with_zero_task_count()
    {
        _testDb.Db.Projects.Add(new Project { Name = "Пустой", Color = "#6366f1" });
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(CancellationToken.None);

        var item = Assert.Single(result);
        Assert.Equal("Пустой", item.Name);
        Assert.Equal(0, item.TaskCount);
    }

    [Fact]
    public async Task Handle_returns_correct_task_count_per_project()
    {
        var p1 = new Project { Name = "A", Color = "#111111" };
        var p2 = new Project { Name = "B", Color = "#222222" };
        _testDb.Db.Projects.AddRange(p1, p2);
        await _testDb.Db.SaveChangesAsync();

        _testDb.Db.Tasks.AddRange(
            new TaskItem { Title = "1", ProjectId = p1.Id },
            new TaskItem { Title = "2", ProjectId = p1.Id },
            new TaskItem { Title = "3", ProjectId = p2.Id });
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(CancellationToken.None);

        Assert.Equal(2, result.Single(x => x.Id == p1.Id).TaskCount);
        Assert.Equal(1, result.Single(x => x.Id == p2.Id).TaskCount);
    }

    [Fact]
    public async Task Handle_orders_projects_by_name()
    {
        _testDb.Db.Projects.AddRange(
            new Project { Name = "Zeta", Color = "#111111" },
            new Project { Name = "Alpha", Color = "#222222" },
            new Project { Name = "Mike", Color = "#333333" });
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(CancellationToken.None);

        Assert.Equal(new[] { "Alpha", "Mike", "Zeta" },
            result.Select(x => x.Name).ToArray());
    }
}