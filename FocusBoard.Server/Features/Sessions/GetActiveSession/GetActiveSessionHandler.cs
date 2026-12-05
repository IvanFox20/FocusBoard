using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public class GetActiveSessionHandler(AppDbContext db, HybridCache cache)
{
    private static readonly TimeSpan StaleBuffer = TimeSpan.FromMinutes(5);

    public async Task<ActiveSessionDto?> Handle(CancellationToken ct)
    {
        var session = await db.PomodoroSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Status == SessionStatus.Running, ct);

        if (session is null) return null;

        DateTimeOffset staleDeadline;
        if (session.PausedAt.HasValue)
        {
            staleDeadline = session.PausedAt.Value.AddMinutes(30);
        }
        else
        {
            staleDeadline = session.StartedAt
                .AddSeconds(session.PlannedDurationSeconds)
                .Add(StaleBuffer);
        }

        if (DateTimeOffset.UtcNow > staleDeadline)
        {
            var tracked = await db.PomodoroSessions.FindAsync([session.Id], ct);
            if (tracked is not null && tracked.Status == SessionStatus.Running)
            {
                tracked.Status = SessionStatus.Interrupted;

                if (tracked.PausedAt.HasValue)
                {
                    tracked.EndedAt = tracked.PausedAt.Value;
                    var workedBeforePause =
                        (int)(tracked.PausedAt.Value - tracked.StartedAt).TotalSeconds
                        - tracked.TotalPausedSeconds;
                    tracked.ActualDurationSeconds =
                        Math.Clamp(workedBeforePause, 0, tracked.PlannedDurationSeconds);
                }
                else
                {
                    tracked.EndedAt = tracked.StartedAt.AddSeconds(tracked.PlannedDurationSeconds);
                    tracked.ActualDurationSeconds =
                        Math.Max(0, tracked.PlannedDurationSeconds - tracked.TotalPausedSeconds);
                }

                tracked.PausedAt = null;
                await db.SaveChangesAsync(ct);
                await cache.RemoveAsync(CacheKeys.SessionsActive, ct);
            }
            return null;
        }

        var anchor = session.PausedAt ?? DateTimeOffset.UtcNow;
        var elapsed2 = (int)(anchor - session.StartedAt).TotalSeconds - session.TotalPausedSeconds;
        elapsed2 = Math.Max(0, elapsed2);
        var remaining = Math.Max(0, session.PlannedDurationSeconds - elapsed2);

        return new ActiveSessionDto(
            session.Id, session.TaskItemId, session.Mode,
            session.StartedAt, session.PausedAt, session.TotalPausedSeconds,
            session.PlannedDurationSeconds, remaining, elapsed2);
    }
}