using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.PauseSession;

public class PauseSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SessionDto?> Handle(int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions.FindAsync([id], ct);
        if (session is null || session.Status != SessionStatus.Running) return null;

        // Идемпотентность: уже на паузе — вернуть как есть
        if (session.PausedAt.HasValue)
        {
            return ToDto(session);
        }

        session.PausedAt = DateTimeOffset.UtcNow;
        session.LastHeartbeatAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SessionsActive, ct);

        return ToDto(session);
    }

    private static SessionDto ToDto(PomodoroSession s) => new(
        s.Id, s.TaskItemId, s.Mode, s.Status,
        s.StartedAt, s.EndedAt, s.PausedAt, s.TotalPausedSeconds,
        s.PlannedDurationSeconds, s.ActualDurationSeconds);
}