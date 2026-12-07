using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Projects.UpdateProject;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Projects.UpdateProject;

public class UpdateProjectHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateProjectHandler _handler;
    private readonly int _userId;

    public UpdateProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateProjectHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    private async Task<Project> SeedAsync(string name = "Старое", string color = "#111111")
    {
        var p = new Project { Name = name, Color = color, UserId = _userId };
        _testDb.Db.Projects.Add(p);
        await _testDb.Db.SaveChangesAsync();
        return p;
    }

    [Fact]
    public async Task Handle_returns_null_when_not_found()
    {
        var result = await _handler.Handle(_userId, 99999,
            new UpdateProjectRequest("X", "#6366f1"), CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_returns_null_for_other_users_project()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        var project = await SeedAsync();

        var result = await _handler.Handle(otherUserId, project.Id,
            new UpdateProjectRequest("Hacked", "#000000"), CancellationToken.None);

        Assert.Null(result);
        var saved = await _testDb.Db.Projects.FindAsync(project.Id);
        Assert.Equal("Старое", saved!.Name);
    }

    [Fact]
    public async Task Handle_updates_name_and_color()
    {
        var project = await SeedAsync();

        var dto = await _handler.Handle(_userId, project.Id,
            new UpdateProjectRequest("Новое", "#22c55e"), CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("Новое", dto.Name);

        var saved = await _testDb.Db.Projects.FindAsync(project.Id);
        Assert.Equal("Новое", saved!.Name);
        Assert.Equal("#22c55e", saved.Color);
    }

    [Fact]
    public async Task Handle_trims_whitespace()
    {
        var project = await SeedAsync();

        var dto = await _handler.Handle(_userId, project.Id,
            new UpdateProjectRequest("  Новое  ", "#22c55e"), CancellationToken.None);

        Assert.Equal("Новое", dto!.Name);
    }

    [Fact]
    public async Task Handle_invalidates_both_cache_keys()
    {
        var project = await SeedAsync();

        await _handler.Handle(_userId, project.Id,
            new UpdateProjectRequest("Новое", "#22c55e"), CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectById(_userId, project.Id), _cache.RemovedKeys);
    }
}