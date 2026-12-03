using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public class StartSessionHandler(AppDbContext db, HybridCache cache)
{
    // Через сколько после дедлайна считаем «зависшую» сессию прерванной
    private static readonly TimeSpan StaleBuffer = TimeSpan.FromMinutes(5);

    public async Task<SessionDto?> Handle(StartSessionRequest request, CancellationToken ct)
    {
        // 1. Если есть активная — либо возвращаем её, либо 409
        var active = await db.PomodoroSessions
            .FirstOrDefaultAsync(s => s.Status == SessionStatus.Running, ct);

        if (active is not null)
        {
            // «Зависшая»? (прошло больше planned + буфер)
            var deadline = active.StartedAt
                .AddSeconds(active.PlannedDurationSeconds)
                .Add(StaleBuffer);

            if (DateTime.UtcNow > deadline)
            {
                active.Status = SessionStatus.Interrupted;
                active.EndedAt = deadline;
                active.ActualDurationSeconds = active.PlannedDurationSeconds;
                await db.SaveChangesAsync(ct);
                // продолжаем — создадим новую
            }
            else
            {
                // Реальная активная сессия — вернуть null → 409
                return null;
            }
        }

        // 2. Задача (если указана) — должна существовать
        if (request.TaskItemId.HasValue)
        {
            var exists = await db.Tasks
                .AnyAsync(t => t.Id == request.TaskItemId.Value, ct);
            if (!exists) return null;
        }

        // 3. Длительность — из настроек
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct)
                       ?? new UserSettings();

        var plannedSeconds = request.Mode switch
        {
            SessionMode.Focus => settings.FocusDurationMinutes * 60,
            SessionMode.ShortBreak => settings.ShortBreakMinutes * 60,
            SessionMode.LongBreak => settings.LongBreakMinutes * 60,
            _ => throw new ArgumentOutOfRangeException()
        };

        var session = new PomodoroSession
        {
            TaskItemId = request.TaskItemId,
            Mode = request.Mode,
            Status = SessionStatus.Running,
            StartedAt = DateTime.UtcNow,
            PlannedDurationSeconds = plannedSeconds
        };

        db.PomodoroSessions.Add(session);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SessionsActive, ct);

        return new SessionDto(
            session.Id, session.TaskItemId, session.Mode, session.Status,
            session.StartedAt, session.EndedAt,
            session.PlannedDurationSeconds, session.ActualDurationSeconds);
    }
}