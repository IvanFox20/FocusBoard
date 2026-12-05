using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.ResumeSession;

public class ResumeSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SessionDto?> Handle(int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions.FindAsync([id], ct);
        if (session is null || session.Status != SessionStatus.Running) return null;

        // Идемпотентность: не на паузе — вернуть как есть
        if (!session.PausedAt.HasValue)
        {
            return ToDto(session);
        }

        var now = DateTime.UtcNow;
        session.TotalPausedSeconds += (int)(now - session.PausedAt.Value).TotalSeconds;
        session.PausedAt = null;
        session.LastHeartbeatAt = now;

        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.SessionsActive, ct);

        return ToDto(session);
    }

    private static SessionDto ToDto(PomodoroSession s) => new(
        s.Id, s.TaskItemId, s.Mode, s.Status,
        s.StartedAt, s.EndedAt, s.PausedAt, s.TotalPausedSeconds,
        s.PlannedDurationSeconds, s.ActualDurationSeconds);
}