using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.DeleteTask;

public class DeleteTaskHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int userId, int id, CancellationToken ct)
    {
        var task = await db.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.Project.UserId == userId, ct);
        if (task is null) return false;

        var projectId = task.ProjectId;

        // Явно отвязываем сессии (TaskItemId = null), т.к. FK — NoAction
        var sessions = await db.PomodoroSessions
            .Where(s => s.TaskItemId == id)
            .ToListAsync(ct);
        foreach (var s in sessions) s.TaskItemId = null;

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);

        foreach (var key in CacheKeys.AllTaskKeysForProject(userId, projectId))
            await cache.RemoveAsync(key, ct);

        await cache.RemoveAsync(CacheKeys.ProjectsAll(userId), ct);
        await CacheKeys.InvalidateStats(cache, userId, ct);

        return true;
    }
}