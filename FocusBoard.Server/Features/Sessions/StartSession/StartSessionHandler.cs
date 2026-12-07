using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public class StartSessionHandler(AppDbContext db, HybridCache cache)
{
    private static readonly TimeSpan StaleBuffer = TimeSpan.FromMinutes(5);

    public async Task<SessionDto?> Handle(
        int userId,
        StartSessionRequest request,
        CancellationToken ct)
    {
        var active = await db.PomodoroSessions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == SessionStatus.Running, ct);

        if (active is not null)
        {
            DateTimeOffset staleDeadline;
            if (active.PausedAt.HasValue)
            {
                var anchor = active.LastHeartbeatAt ?? active.PausedAt.Value;
                staleDeadline = anchor.AddMinutes(30);
            }
            else if (active.LastHeartbeatAt.HasValue)
            {
                staleDeadline = active.LastHeartbeatAt.Value
                    .Add(CacheKeys.HeartbeatStaleThreshold);
            }
            else
            {
                staleDeadline = active.StartedAt
                    .AddSeconds(active.PlannedDurationSeconds)
                    .Add(StaleBuffer);
            }

            if (DateTimeOffset.UtcNow > staleDeadline)
            {
                active.Status = SessionStatus.Interrupted;

                DateTimeOffset workEnd = active.PausedAt.HasValue
                    ? active.PausedAt.Value
                    : active.LastHeartbeatAt ?? active.StartedAt;

                var plannedEnd = active.StartedAt.AddSeconds(active.PlannedDurationSeconds);
                if (workEnd > plannedEnd) workEnd = plannedEnd;

                active.EndedAt = workEnd;
                var rawElapsed = (int)(workEnd - active.StartedAt).TotalSeconds;
                active.ActualDurationSeconds = Math.Max(
                    0,
                    Math.Min(
                        rawElapsed - active.TotalPausedSeconds,
                        active.PlannedDurationSeconds));

                active.PausedAt = null;
                await db.SaveChangesAsync(ct);
                await CacheKeys.InvalidateStats(cache, userId, ct);
            }
            else
            {
                return null;
            }
        }

        // Задача — должна принадлежать пользователю
        if (request.TaskItemId.HasValue)
        {
            var exists = await db.Tasks
                .AnyAsync(t => t.Id == request.TaskItemId.Value && t.Project.UserId == userId, ct);
            if (!exists) return null;
        }

        var settings = await db.UserSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, ct) ?? new UserSettings();

        var plannedSeconds = request.Mode switch
        {
            SessionMode.Focus => settings.FocusDurationMinutes * 60,
            SessionMode.ShortBreak => settings.ShortBreakMinutes * 60,
            SessionMode.LongBreak => settings.LongBreakMinutes * 60,
            _ => throw new ArgumentOutOfRangeException()
        };

        var now = DateTimeOffset.UtcNow;
        var session = new PomodoroSession
        {
            UserId = userId,
            TaskItemId = request.TaskItemId,
            Mode = request.Mode,
            Status = SessionStatus.Running,
            StartedAt = now,
            LastHeartbeatAt = now,
            PlannedDurationSeconds = plannedSeconds
        };

        db.PomodoroSessions.Add(session);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SessionsActive(userId), ct);

        return new SessionDto(
            session.Id, session.TaskItemId, session.Mode, session.Status,
            session.StartedAt, session.EndedAt,
            session.PausedAt, session.TotalPausedSeconds,
            session.PlannedDurationSeconds, session.ActualDurationSeconds);
    }
}