using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Features.Projects.GetProjects;
using FocusBoard.Server.Features.Projects.UpdateProject;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Isolation;

public class ProjectsIsolationTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateProjectHandler _create;
    private readonly GetProjectsHandler _getAll;
    private readonly UpdateProjectHandler _update;
    private readonly DeleteProjectHandler _delete;
    private readonly int _aliceId;
    private readonly int _bobId;

    public ProjectsIsolationTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();

        _create = new CreateProjectHandler(_testDb.Db, _cache);
        _getAll = new GetProjectsHandler(_testDb.Db, _cache);
        _update = new UpdateProjectHandler(_testDb.Db, _cache);
        _delete = new DeleteProjectHandler(_testDb.Db, _cache);

        _aliceId = _testDb.CreateUserAsync("alice@test.com", "password123").GetAwaiter().GetResult();
        _bobId = _testDb.CreateUserAsync("bob@test.com", "password123").GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task GetProjects_returns_only_current_users_projects()
    {
        await _create.Handle(_aliceId, new CreateProjectRequest("Alice P", "#ff0000"), CancellationToken.None);
        await _create.Handle(_bobId, new CreateProjectRequest("Bob P", "#00ff00"), CancellationToken.None);

        var aliceProjects = await _getAll.Handle(_aliceId, CancellationToken.None);
        var bobProjects = await _getAll.Handle(_bobId, CancellationToken.None);

        var aliceSingle = Assert.Single(aliceProjects);
        Assert.Equal("Alice P", aliceSingle.Name);

        var bobSingle = Assert.Single(bobProjects);
        Assert.Equal("Bob P", bobSingle.Name);
    }

    [Fact]
    public async Task UpdateProject_returns_null_for_other_users_project()
    {
        var aliceProject = await _create.Handle(_aliceId,
            new CreateProjectRequest("Alice P", "#ff0000"), CancellationToken.None);

        var result = await _update.Handle(_bobId, aliceProject.Id,
            new UpdateProjectRequest("Hacked", "#000000"), CancellationToken.None);

        Assert.Null(result);

        // Проект не изменился
        var saved = await _testDb.Db.Projects.FindAsync(aliceProject.Id);
        Assert.Equal("Alice P", saved!.Name);
    }

    [Fact]
    public async Task DeleteProject_returns_false_for_other_users_project()
    {
        var aliceProject = await _create.Handle(_aliceId,
            new CreateProjectRequest("Alice P", "#ff0000"), CancellationToken.None);

        var deleted = await _delete.Handle(_bobId, aliceProject.Id, CancellationToken.None);

        Assert.False(deleted);
        Assert.NotNull(await _testDb.Db.Projects.FindAsync(aliceProject.Id));
    }

    [Fact]
    public async Task Projects_all_of_one_user_are_cached_independently()
    {
        await _create.Handle(_aliceId, new CreateProjectRequest("Alice P", "#ff0000"), CancellationToken.None);
        await _getAll.Handle(_aliceId, CancellationToken.None);

        // Запрос Боба должен промахнуться по кэшу Алисы
        var bobProjects = await _getAll.Handle(_bobId, CancellationToken.None);
        Assert.Empty(bobProjects);
    }
}