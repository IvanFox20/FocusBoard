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
        // Не кэшируем: RemainingSeconds зависит от текущего времени,
        // кэш вернёт устаревшее значение. Сначала проверяем кэш на «нет активной»,
        // но проще сходить в БД — запрос лёгкий и по индексу.
        var session = await db.PomodoroSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Status == SessionStatus.Running, ct);

        if (session is null) return null;

        var deadline = session.StartedAt
            .AddSeconds(session.PlannedDurationSeconds)
            .Add(StaleBuffer);

        // «Зависшая» — закрываем и возвращаем null
        if (DateTime.UtcNow > deadline)
        {
            var tracked = await db.PomodoroSessions.FindAsync([session.Id], ct);
            if (tracked is not null && tracked.Status == SessionStatus.Running)
            {
                tracked.Status = SessionStatus.Interrupted;
                tracked.EndedAt = deadline;
                tracked.ActualDurationSeconds = tracked.PlannedDurationSeconds;
                await db.SaveChangesAsync(ct);
                await cache.RemoveAsync(CacheKeys.SessionsActive, ct);
            }
            return null;
        }

        var now = DateTime.UtcNow;
        var elapsed = (int)(now - session.StartedAt).TotalSeconds;
        var remaining = Math.Max(0, session.PlannedDurationSeconds - elapsed);

        return new ActiveSessionDto(
            session.Id, session.TaskItemId, session.Mode,
            session.StartedAt, session.PlannedDurationSeconds,
            remaining, elapsed);
    }
}