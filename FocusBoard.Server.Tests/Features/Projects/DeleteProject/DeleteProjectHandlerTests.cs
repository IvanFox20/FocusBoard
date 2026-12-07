using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Projects.DeleteProject;

public class DeleteProjectHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly DeleteProjectHandler _handler;
    private readonly int _userId;

    public DeleteProjectHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new DeleteProjectHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    private async Task<Project> SeedAsync(string name = "Удалить")
    {
        var p = new Project { Name = name, Color = "#6366f1", UserId = _userId };
        _testDb.Db.Projects.Add(p);
        await _testDb.Db.SaveChangesAsync();
        return p;
    }

    [Fact]
    public async Task Handle_returns_false_when_not_found()
    {
        Assert.False(await _handler.Handle(_userId, 99999, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_returns_false_for_other_users_project()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");
        var project = await SeedAsync();

        Assert.False(await _handler.Handle(otherUserId, project.Id, CancellationToken.None));
        Assert.NotNull(await _testDb.Db.Projects.FindAsync(project.Id));
    }

    [Fact]
    public async Task Handle_deletes_project()
    {
        var project = await SeedAsync();

        Assert.True(await _handler.Handle(_userId, project.Id, CancellationToken.None));
        Assert.Null(await _testDb.Db.Projects.FindAsync(project.Id));
    }

    [Fact]
    public async Task Handle_cascades_task_deletion()
    {
        var project = await SeedAsync();
        _testDb.Db.Tasks.AddRange(
            new TaskItem { Title = "1", ProjectId = project.Id, SortOrder = 1 },
            new TaskItem { Title = "2", ProjectId = project.Id, SortOrder = 2 });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        Assert.Equal(0, await _testDb.Db.Tasks.CountAsync());
    }

    [Fact]
    public async Task Handle_nulls_out_session_task_ids()
    {
        // FK PomodoroSessions.TaskItemId — NoAction, обнуляется вручную
        var project = await SeedAsync();
        var task = new TaskItem { Title = "1", ProjectId = project.Id, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        await _testDb.Db.SaveChangesAsync();

        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            TaskItemId = task.Id,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Completed,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
            EndedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PlannedDurationSeconds = 1500,
            ActualDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        var session = await _testDb.Db.PomodoroSessions.SingleAsync();
        Assert.Null(session.TaskItemId);
    }

    [Fact]
    public async Task Handle_invalidates_project_and_task_caches()
    {
        var project = await SeedAsync();

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.ProjectsAll(_userId), _cache.RemovedKeys);
        Assert.Contains(CacheKeys.ProjectById(_userId, project.Id), _cache.RemovedKeys);
        Assert.Contains($"tasks:user={_userId}:project={project.Id}:status=any",
            _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_invalidates_stats_cache()
    {
        var project = await SeedAsync();

        await _handler.Handle(_userId, project.Id, CancellationToken.None);

        Assert.Contains(CacheKeys.StatsTag(_userId), _cache.RemovedTags);
    }
}