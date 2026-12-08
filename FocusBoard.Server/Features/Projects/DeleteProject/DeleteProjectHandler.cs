using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.DeleteProject;

public class DeleteProjectHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int userId, int id, CancellationToken ct)
    {
        var project = await db.Projects
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, ct);
        if (project is null) return false;

        // Сессии не удаляются каскадом (FK TaskItemId — NoAction), поэтому
        // сначала отвязываем их от задач проекта.
        var sessionTaskIds = await db.Tasks
            .Where(t => t.ProjectId == id)
            .Select(t => t.Id)
            .ToListAsync(ct);

        if (sessionTaskIds.Count > 0)
        {
            var sessions = await db.PomodoroSessions
                .Where(s => s.TaskItemId != null
                            && sessionTaskIds.Contains(s.TaskItemId.Value))
                .ToListAsync(ct);
            foreach (var s in sessions) s.TaskItemId = null;
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync(ct);

        // Чистим кэш проекта, его задач, тегов и статистики.
        await cache.RemoveAsync(CacheKeys.ProjectsAll(userId), ct);
        await cache.RemoveAsync(CacheKeys.ProjectById(userId, id), ct);

        foreach (var key in CacheKeys.AllTaskKeysForProject(userId, id))
            await cache.RemoveAsync(key, ct);

        var remainingProjectIds = await db.Projects.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.Id)
            .ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, userId, remainingProjectIds, ct);

        await CacheKeys.InvalidateStats(cache, userId, ct);

        return true;
    }
}