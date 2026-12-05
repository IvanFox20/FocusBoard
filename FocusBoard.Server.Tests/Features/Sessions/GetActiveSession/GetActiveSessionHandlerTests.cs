using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetActiveSessionHandler _handler;

    public GetActiveSessionHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetActiveSessionHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_null_when_no_active_session()
    {
        var dto = await _handler.Handle(CancellationToken.None);
        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_returns_active_session_with_computed_remaining()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-60),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal(session.Id, dto.Id);
        Assert.InRange(dto.ElapsedSeconds, 58, 62);
        Assert.InRange(dto.RemainingSeconds, 1438, 1442);
        Assert.Equal(1500, dto.PlannedDurationSeconds);
    }

    [Fact]
    public async Task Handle_returns_paused_session_with_frozen_remaining()
    {
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            PausedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddMinutes(-3),
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.NotNull(dto);
        Assert.NotNull(dto.PausedAt);
        // elapsed до паузы: 5 - 3 = 2 мин = 120 сек (не 5 минут!)
        Assert.InRange(dto.ElapsedSeconds, 118, 122);
    }

    // ═══════════════════════════════════════════════════════════
    // Stale detection через heartbeat
    // ═══════════════════════════════════════════════════════════

    [Fact]
    public async Task Handle_closes_stale_session_at_last_heartbeat()
    {
        // Сессия стартовала 3 часа назад, но heartbeat был только через 5 минут
        var started = DateTimeOffset.UtcNow.AddHours(-3);
        var lastHeartbeat = started.AddMinutes(5);

        var stale = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = started,
            LastHeartbeatAt = lastHeartbeat,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(stale);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Null(dto);

        var closed = await _testDb.Db.PomodoroSessions.FindAsync(stale.Id);
        Assert.Equal(SessionStatus.Interrupted, closed!.Status);
        // EndedAt = момент последнего heartbeat, не now
        Assert.Equal(lastHeartbeat, closed.EndedAt);
        // ActualDurationSeconds ≈ 300 сек (5 мин)
        Assert.InRange(closed.ActualDurationSeconds!.Value, 295, 305);
    }

    [Fact]
    public async Task Handle_does_not_close_session_when_heartbeat_recent()
    {
        // Сессия идёт уже 3 часа, но heartbeat был 30 секунд назад
        // (пользователь открыл вкладку, потом ушёл в другую, но браузер шлёт heartbeat)
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-3),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.NotNull(dto);
    }

    [Fact]
    public async Task Handle_caps_actual_duration_at_planned_when_heartbeat_beyond_planned()
    {
        // StartedAt 2 часа назад, heartbeat 1 минуту назад,
        // plan = 25 мин. Работа засчитывается = 25 мин (не больше)
        var started = DateTimeOffset.UtcNow.AddHours(-2);
        var lastHeartbeat = DateTimeOffset.UtcNow.AddMinutes(-1);

        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = started,
            LastHeartbeatAt = lastHeartbeat,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        // Чтобы закрыть — heartbeat должен быть stale (2+ мин назад)
        // Но если lastHeartbeat недавний, staleDeadline = lastHeartbeat + 2 min > now,
        // и сессия НЕ закроется. Для этого теста "capped" нужен stale:
        // heartbeat = 3 часа назад + 1 час после старта
        session.LastHeartbeatAt = started.AddHours(1); // 1 час назад, сессия работала 1 час
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(CancellationToken.None);

        var closed = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Interrupted, closed!.Status);
        // Работа = 1 час, но plan = 25 мин → cap на 1500
        Assert.Equal(1500, closed.ActualDurationSeconds);
    }

    [Fact]
    public async Task Handle_invalidates_active_session_and_stats_cache()
    {
        var started = DateTimeOffset.UtcNow.AddHours(-3);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = started,
            LastHeartbeatAt = started.AddMinutes(5),
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(CancellationToken.None);

        Assert.Contains(CacheKeys.SessionsActive, _cache.RemovedKeys);
        Assert.Contains(CacheKeys.StatsTag, _cache.RemovedTags);
    }

    [Fact]
    public async Task Handle_ignores_completed_and_interrupted_sessions()
    {
        _testDb.Db.PomodoroSessions.AddRange(
            new PomodoroSession
            {
                Mode = SessionMode.Focus,
                Status = SessionStatus.Completed,
                StartedAt = DateTimeOffset.UtcNow.AddHours(-1),
                EndedAt = DateTimeOffset.UtcNow.AddMinutes(-35),
                PlannedDurationSeconds = 1500,
                ActualDurationSeconds = 1500
            },
            new PomodoroSession
            {
                Mode = SessionMode.Focus,
                Status = SessionStatus.Interrupted,
                StartedAt = DateTimeOffset.UtcNow.AddMinutes(-40),
                EndedAt = DateTimeOffset.UtcNow.AddMinutes(-35),
                PlannedDurationSeconds = 1500,
                ActualDurationSeconds = 300
            });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Null(dto);
    }

    [Fact]
    public async Task Handle_closes_paused_session_after_30_minutes()
    {
        // Стартовала 50 минут назад, пауза 40 минут назад → работал 10 минут,
        // потом на паузе (без heartbeat) 40 минут → stale
        var pausedAt = DateTimeOffset.UtcNow.AddMinutes(-40);
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-50),
            PausedAt = pausedAt,
            LastHeartbeatAt = pausedAt,
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Null(dto);

        var closed = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Interrupted, closed!.Status);
        // EndedAt = PausedAt (момент паузы), не now
        Assert.Equal(pausedAt, closed.EndedAt);   // ← было session.PausedAt
                                                  // Работа = 10 минут = 600 сек
        Assert.InRange(closed.ActualDurationSeconds!.Value, 595, 605);
    }

    [Fact]
    public async Task Handle_does_not_close_paused_session_with_recent_heartbeat()
    {
        // На паузе 10 минут, но heartbeat был 30 секунд назад
        // (пользователь на паузе, но вкладка открыта) — не stale
        var session = new PomodoroSession
        {
            Mode = SessionMode.Focus,
            Status = SessionStatus.Running,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-20),
            PausedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
            LastHeartbeatAt = DateTimeOffset.UtcNow.AddSeconds(-30),
            TotalPausedSeconds = 0,
            PlannedDurationSeconds = 1500
        };
        _testDb.Db.PomodoroSessions.Add(session);
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.NotNull(dto);
        Assert.NotNull(dto.PausedAt);
    }
}