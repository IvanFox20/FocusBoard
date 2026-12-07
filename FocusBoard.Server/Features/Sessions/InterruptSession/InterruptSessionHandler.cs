using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.InterruptSession;

public class InterruptSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SessionDto?> Handle(int userId, int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);
        if (session is null) return null;

        if (session.Status != SessionStatus.Running)
            return ToDto(session);

        var now = DateTimeOffset.UtcNow;

        if (session.PausedAt.HasValue)
        {
            session.TotalPausedSeconds += (int)(now - session.PausedAt.Value).TotalSeconds;
            session.PausedAt = null;
        }

        session.EndedAt = now;
        var elapsed = (int)(now - session.StartedAt).TotalSeconds;
        session.ActualDurationSeconds = Math.Max(
            0,
            Math.Min(elapsed - session.TotalPausedSeconds, session.PlannedDurationSeconds));
        session.Status = SessionStatus.Interrupted;

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SessionsActive(userId), ct);
        await CacheKeys.InvalidateStats(cache, userId, ct);

        if (session.TaskItemId.HasValue && session.Mode == SessionMode.Focus)
        {
            var task = await db.Tasks.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == session.TaskItemId.Value, ct);
            if (task is not null)
            {
                foreach (var key in CacheKeys.AllTaskKeysForProject(userId, task.ProjectId))
                    await cache.RemoveAsync(key, ct);
                await cache.RemoveAsync(CacheKeys.ProjectsAll(userId), ct);
            }
        }

        return ToDto(session);
    }

    private static SessionDto ToDto(PomodoroSession s) => new(
        s.Id, s.TaskItemId, s.Mode, s.Status,
        s.StartedAt, s.EndedAt, s.PausedAt, s.TotalPausedSeconds,
        s.PlannedDurationSeconds, s.ActualDurationSeconds);
}