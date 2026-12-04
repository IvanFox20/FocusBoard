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
    private readonly int _taskId;

    public StartSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new StartSessionHandler(_testDb.Db, _cache);

        var project = new Project { Name = "Test", Color = "#6366f1" };
        _testDb.Db.Projects.Add(project);
        _testDb.Db.SaveChanges();

        var task = new TaskItem
        {
            Title = "Task",
            ProjectId = project.Id,
            SortOrder = 1
        };
        _testDb.Db.Tasks.Add(task);
        _testDb.Db.SaveChanges();
        _taskId = task.Id;
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_uses_default_focus_duration_when_no_settings()
    {
        var dto = await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(25 * 60, dto.PlannedDurationSeconds);
        Assert.Equal(SessionMode.Focus, dto.Mode);
        Assert.Equal(SessionStatus.Running, dto.Status);
        Assert.Equal(_taskId, dto.TaskItemId);
    }

    [Fact]
    public async Task Handle_uses_custom_focus_duration_from_settings()
    {
        _testDb.Db.UserSettings.Add(new UserSettings { FocusDurationMinutes = 50 });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.Equal(50 * 60, dto!.PlannedDurationSeconds);
    }

    [Fact]
    public async Task Handle_uses_custom_short_break_duration()
    {
        _testDb.Db.UserSettings.Add(new UserSettings { ShortBreakMinutes = 10 });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(null, SessionMode.ShortBreak),
            CancellationToken.None);

        Assert.Equal(10 * 60, dto!.PlannedDurationSeconds);
        Assert.Null(dto.TaskItemId);
    }

    [Fact]
    public async Task Handle_uses_custom_long_break_duration()
    {
        _testDb.Db.UserSettings.Add(new UserSettings { LongBreakMinutes = 30 });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(null, SessionMode.LongBreak),
            CancellationToken.None);

        Assert.Equal(30 * 60, dto!.PlannedDurationSeconds);
    }

    [Fact]
    public async Task Handle_returns_null_when_task_not_found()
    {
        var dto = await _handler.Handle(
            new StartSessionRequest(99999, SessionMode.Focus),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_null_when_active_session_exists()
    {
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddSeconds(-60),
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_closes_stale_session_and_starts_new_one()
    {
        // «Зависшая»: стартовала 2 часа назад, план 25 мин + 5 мин буфер
        var stale = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddHours(-2),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(stale);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.NotNull(dto);
        Assert.NotEqual(stale.Id, dto.Id);

        var old = await _testDb.Db.PomodoroSessions.FindAsync(stale.Id);
        Assert.Equal(SessionStatus.Interrupted, old!.Status);
        Assert.NotNull(old.EndedAt);

        var fresh = await _testDb.Db.PomodoroSessions.FindAsync(dto.Id);
        Assert.Equal(SessionStatus.Running, fresh!.Status);
    }

    [Fact]
    public async Task Handle_does_not_treat_recent_active_session_as_stale()
    {
        _testDb.Db.PomodoroSessions.Add(new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow.AddMinutes(-5),   // ещё в плане
            PlannedDurationSeconds = 1500
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_invalidates_active_session_cache()
    {
        await _handler.Handle(
            new StartSessionRequest(_taskId, SessionMode.Focus),
            CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
    }
}