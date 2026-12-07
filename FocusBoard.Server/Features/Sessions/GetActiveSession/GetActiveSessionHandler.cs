using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<ActiveSessionDto?> Handle(int userId, CancellationToken ct)
    {
        var session = await db.PomodoroSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == SessionStatus.Running, ct);

        if (session is null) return null;

        DateTimeOffset staleDeadline;
        if (session.PausedAt.HasValue)
        {
            var anchor = session.LastHeartbeatAt ?? session.PausedAt.Value;
            staleDeadline = anchor.AddMinutes(30);
        }
        else if (session.LastHeartbeatAt.HasValue)
        {
            staleDeadline = session.LastHeartbeatAt.Value
                .Add(CacheKeys.HeartbeatStaleThreshold);
        }
        else
        {
            staleDeadline = session.StartedAt
                .AddSeconds(session.PlannedDurationSeconds)
                .Add(TimeSpan.FromMinutes(5));
        }

        if (DateTimeOffset.UtcNow > staleDeadline)
        {
            var tracked = await db.PomodoroSessions
                .FirstOrDefaultAsync(s => s.Id == session.Id && s.UserId == userId, ct);
            if (tracked is not null && tracked.Status == SessionStatus.Running)
            {
                tracked.Status = SessionStatus.Interrupted;

                var workEnd = tracked.PausedAt.HasValue
                    ? tracked.PausedAt.Value
                    : tracked.LastHeartbeatAt ?? tracked.StartedAt;

                var plannedEnd = tracked.StartedAt.AddSeconds(tracked.PlannedDurationSeconds);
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
                await cache.RemoveAsync(CacheKeys.SessionsActive(userId), ct);
                await CacheKeys.InvalidateStats(cache, userId, ct);
            }
            return null;
        }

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