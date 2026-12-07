using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Features.Sessions.Heartbeat;

public class HeartbeatSessionHandler(AppDbContext db)
{
    public async Task<bool> Handle(int userId, int id, CancellationToken ct)
    {
        var session = await db.PomodoroSessions
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);

        if (session is null || session.Status != SessionStatus.Running) return false;

        session.LastHeartbeatAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }
}