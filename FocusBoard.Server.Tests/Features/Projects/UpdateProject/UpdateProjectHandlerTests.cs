using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Projects.UpdateProject;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Projects.UpdateProject;

public class UpdateProjectHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateProjectHandler _handler;

    public UpdateProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateProjectHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_project_not_found()
    {
        var result = await _handler.Handle(
            999,
            new UpdateProjectRequest("Новое", "#6366f1"),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_updates_name_and_color()
    {
        var project = new Project { Name = "Старое", Color = "#111111" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(
            project.Id,
            new UpdateProjectRequest("Новое", "#22c55e"),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Новое", result.Name);
        Assert.Equal("#22c55e", result.Color);

        var updated = await _testDb.Db.Projects.FindAsync(project.Id);
        Assert.Equal("Новое", updated!.Name);
        Assert.Equal("#22c55e", updated.Color);
    }

    [Fact]
    public async Task Handle_trims_name_whitespace()
    {
        var project = new Project { Name = "Старое", Color = "#111111" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        var result = await _handler.Handle(
            project.Id,
            new UpdateProjectRequest("  Новое  ", "#22c55e"),
            CancellationToken.None);

        Assert.Equal("Новое", result!.Name);
    }

    [Fact]
    public async Task Handle_invalidates_both_cache_keys()
    {
        var project = new Project { Name = "Старое", Color = "#111111" };
        _testDb.Db.Projects.Add(project);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            project.Id,
            new UpdateProjectRequest("Новое", "#22c55e"),
            CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectById(project.Id), _cache.RemovedKeys);
    }
}