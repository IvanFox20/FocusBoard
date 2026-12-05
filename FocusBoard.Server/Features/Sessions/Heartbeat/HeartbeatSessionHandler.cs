using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.Heartbeat;

public class HeartbeatSessionHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions.FindAsync([id], ct);
        if (session is null || session.Status != SessionStatus.Running) return false;

        session.LastHeartbeatAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }
}