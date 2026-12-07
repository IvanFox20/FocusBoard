using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.StartSession;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Sessions.StartSession;

public class StartSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly StartSessionHandler _handler;
    private readonly int _userId;
    private readonly int _taskId;

    public StartSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new StartSessionHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();

        var project = new Project { Name = "P", Color = "#6366f1", UserId = _userId };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();

        var task = new TaskItem { Title = "T", ProjectId = project.Id, SortOrder = 1 };
        _testDb.Db.Tasks.Add(task);
        _testDb.Db.SaveChanges();
        _taskId = task.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_uses_default_focus_duration()
    {
        var dto = await _handler.Handle(_userId,
            new StartSessionRequest(_taskId, SessionMode.Focus), CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(25 * 60, dto.PlannedDurationSeconds);
        Assert.Equal(SessionStatus.Running, dto.Status);
    }

    [Fact]
    public async Task Handle_creates_session_with_current_user()
    {
        var dto = await _handler.Handle(_userId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        Assert.NotNull(dto);
        var saved = await _testDb.Db.PomodoroSessions.FindAsync(dto.Id);
        Assert.Equal(_userId, saved!.UserId);
    }

    [Fact]
    public async Task Handle_returns_null_when_task_belongs_to_other_user()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        var dto = await _handler.Handle(otherUserId,
            new StartSessionRequest(_taskId, SessionMode.Focus), CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_null_when_current_user_has_active_session()
    {
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = _userId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_allows_other_user_active_session_simultaneously()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            UserId = otherUserId,
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);
        Assert.NotNull(dto);
    }

    [Fact]
    public async Task Handle_invalidates_active_session_cache()
    {
        await _handler.Handle(_userId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive(_userId), _cache.RemovedKeys);
    }
}