using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<ActiveSessionDto?> Handle(CancellationToken ct)
    {
        var session = await db.PomodoroSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Status == SessionStatus.Running, ct);

        if (session is null) return null;

        // ─── Определение stale ────────────────────────────────────
        DateTimeOffset staleDeadline;
        if (session.PausedAt.HasValue)
        {
            // На паузе: 30 минут от последней активности.
            // Heartbeat на паузе идёт (браузер открыт), но порог — 30 мин.
            var anchor = session.LastHeartbeatAt ?? session.PausedAt.Value;
            staleDeadline = anchor.AddMinutes(30);
        }
        else if (session.LastHeartbeatAt.HasValue)
        {
            // Не на паузе: 2 минуты без heartbeat = вкладка закрыта
            staleDeadline = session.LastHeartbeatAt.Value
                .Add(CacheKeys.HeartbeatStaleThreshold);
        }
        else
        {
            // Fallback для старых сессий без heartbeat
            staleDeadline = session.StartedAt
                .AddSeconds(session.PlannedDurationSeconds)
                .Add(TimeSpan.FromMinutes(5));
        }

        if (DateTimeOffset.UtcNow > staleDeadline)
        {
            var tracked = await db.PomodoroSessions.FindAsync([session.Id], ct);
            if (tracked is not null && tracked.Status == SessionStatus.Running)
            {
                tracked.Status = SessionStatus.Interrupted;

                // Работа закончилась:
                // - на паузе → в момент PausedAt
                // - не на паузе → в момент LastHeartbeatAt
                DateTimeOffset workEnd;
                if (tracked.PausedAt.HasValue)
                {
                    workEnd = tracked.PausedAt.Value;
                }
                else
                {
                    workEnd = tracked.LastHeartbeatAt ?? tracked.StartedAt;
                }

                // Ограничиваем плановой длительностью
                var plannedEnd = tracked.StartedAt
                    .AddSeconds(tracked.PlannedDurationSeconds);
                if (workEnd > plannedEnd) workEnd = plannedEnd;

                tracked.EndedAt = workEnd;

                var rawElapsed = (int)(workEnd - tracked.StartedAt).TotalSeconds;
                tracked.ActualDurationSeconds = Math.Max(
                    0,
                    Math.Min(
                        rawElapsed - tracked.TotalPausedSeconds,
                        tracked.PlannedDurationSeconds));

                tracked.PausedAt = null;
                await db.SaveChangesAsync(ct);
                await cache.RemoveAsync(CacheKeys.SessionsActive, ct);
                await CacheKeys.InvalidateStats(cache, ct);
            }
            return null;
        }

        // ─── Расчёт remaining ─────────────────────────────────────
        var anchor2 = session.PausedAt ?? DateTimeOffset.UtcNow;
        var elapsed = (int)(anchor2 - session.StartedAt).TotalSeconds
                      - session.TotalPausedSeconds;
        elapsed = Math.Max(0, elapsed);
        var remaining = Math.Max(0, session.PlannedDurationSeconds - elapsed);

        return new ActiveSessionDto(
            session.Id, session.TaskItemId, session.Mode,
            session.StartedAt, session.PausedAt, session.TotalPausedSeconds,
            session.PlannedDurationSeconds, remaining, elapsed);
    }
}