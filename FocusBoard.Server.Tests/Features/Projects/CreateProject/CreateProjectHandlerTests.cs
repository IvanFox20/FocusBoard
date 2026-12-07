using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Projects.CreateProject;

public class CreateProjectHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly CreateProjectHandler _handler;
    private readonly int _userId;

    public CreateProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateProjectHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_creates_project_bound_to_current_user()
    {
        var dto = await _handler.Handle(_userId,
            new CreateProjectRequest("Учёба", "#22c55e"), CancellationToken.None);

        Assert.True(dto.Id > 0);
        Assert.Equal("Учёба", dto.Name);
        Assert.Equal("#22c55e", dto.Color);

        var saved = await _testDb.Db.Projects.SingleAsync();
        Assert.Equal(_userId, saved.UserId);
    }

    [Fact]
    public async Task Handle_trims_whitespace_in_name()
    {
        var dto = await _handler.Handle(_userId,
            new CreateProjectRequest("  Учёба  ", "#22c55e"), CancellationToken.None);
        Assert.Equal("Учёба", dto.Name);
    }

    [Fact]
    public async Task Handle_sets_created_at_utc()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        await _handler.Handle(_userId,
            new CreateProjectRequest("P", "#6366f1"), CancellationToken.None);

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        var saved = await _testDb.Db.Projects.SingleAsync();
        Assert.InRange(saved.CreatedAt, before, after);
    }

    [Fact]
    public async Task Handle_invalidates_current_users_projects_cache()
    {
        await _handler.Handle(_userId,
            new CreateProjectRequest("P", "#6366f1"), CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_does_not_invalidate_other_users_cache()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        await _handler.Handle(_userId,
            new CreateProjectRequest("P", "#6366f1"), CancellationToken.None);

        Assert.DoesNotContain(CacheKeys.ProjectsAll(otherUserId), _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_allows_same_name_for_different_users()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        await _handler.Handle(_userId,
            new CreateProjectRequest("Учёба", "#22c55e"), CancellationToken.None);
        await _handler.Handle(otherUserId,
            new CreateProjectRequest("Учёба", "#6366f1"), CancellationToken.None);

        Assert.Equal(2, await _testDb.Db.Projects.CountAsync());
    }
}