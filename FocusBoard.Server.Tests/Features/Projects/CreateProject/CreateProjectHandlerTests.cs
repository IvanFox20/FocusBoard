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

    public CreateProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new CreateProjectHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_creates_project_and_returns_dto()
    {
        // Arrange
        var request = new CreateProjectRequest("Учёба", "#22c55e");

        // Act
        var dto = await _handler.Handle(request, CancellationToken.None);

        // Assert: возвращённый DTO
        Assert.True(dto.Id > 0);
        Assert.Equal("Учёба", dto.Name);
        Assert.Equal("#22c55e", dto.Color);

        // Assert: запись реально в БД
        var saved = await _testDb.Db.Projects.SingleAsync();
        Assert.Equal("Учёба", saved.Name);
        Assert.Equal("#22c55e", saved.Color);
    }

    [Fact]
    public async Task Handle_trims_whitespace_in_name()
    {
        var request = new CreateProjectRequest("  Учёба  ", "#22c55e");

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.Equal("Учёба", dto.Name);

        var saved = await _testDb.Db.Projects.SingleAsync();
        Assert.Equal("Учёба", saved.Name);
    }

    [Fact]
    public async Task Handle_sets_created_at_utc()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        await _handler.Handle(
            new CreateProjectRequest("Проект", "#6366f1"),
            CancellationToken.None);

        var after = DateTime.UtcNow.AddSeconds(1);

        var saved = await _testDb.Db.Projects.SingleAsync();
        Assert.InRange(saved.CreatedAt, before, after);
    }

    [Fact]
    public async Task Handle_invalidates_projects_cache()
    {
        await _handler.Handle(
            new CreateProjectRequest("Проект", "#6366f1"),
            CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_allows_duplicate_names()
    {
        // В нашей модели Name не уникально — проверяем, что это не ошибка
        await _handler.Handle(
            new CreateProjectRequest("Учёба", "#22c55e"),
            CancellationToken.None);
        await _handler.Handle(
            new CreateProjectRequest("Учёба", "#6366f1"),
            CancellationToken.None);

        var count = await _testDb.Db.Projects.CountAsync();
        Assert.Equal(2, count);
    }
}