using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.InterruptSession;

public class InterruptSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SessionDto?> Handle(int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions.FindAsync([id], ct);
        if (session is null) return null;

        // Идемпотентность: уже не Running — вернуть как есть
        if (session.Status != SessionStatus.Running)
        {
            return new SessionDto(
                session.Id, session.TaskItemId, session.Mode, session.Status,
                session.StartedAt, session.EndedAt,
                session.PausedAt, session.TotalPausedSeconds,
                session.PlannedDurationSeconds, session.ActualDurationSeconds);
        }

        var now = DateTime.UtcNow;

        if (session.PausedAt.HasValue)
        {
            session.TotalPausedSeconds += (int)(now - session.PausedAt.Value).TotalSeconds;
            session.PausedAt = null;
        }

        session.EndedAt = now;
        var elapsed = (int)(now - session.StartedAt).TotalSeconds;
        session.ActualDurationSeconds = Math.Max(0, elapsed - session.TotalPausedSeconds);
        session.Status = SessionStatus.Interrupted;

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SessionsActive, ct);

        // Инвалидация задач (прогресс мог измениться, если сессия была Focus)
        if (session.TaskItemId.HasValue && session.Mode == SessionMode.Focus)
        {
            var task = await db.Tasks.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == session.TaskItemId.Value, ct);
            if (task is not null)
            {
                foreach (var key in CacheKeys.AllTaskKeysForProject(task.ProjectId))
                    await cache.RemoveAsync(key, ct);
            }
        }

        return new SessionDto(
            session.Id, session.TaskItemId, session.Mode, session.Status,
            session.StartedAt, session.EndedAt,
            session.PausedAt, session.TotalPausedSeconds,
            session.PlannedDurationSeconds, session.ActualDurationSeconds);
    }
}