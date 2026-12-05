using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.DeleteTask;

public class DeleteTaskHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int id, CancellationToken ct)
    {
        var task = await db.Tasks.FindAsync([id], ct);
        if (task is null) return false;

        var projectId = task.ProjectId;

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);

        // Кэши задач проекта
        foreach (var key in CacheKeys.AllTaskKeysForProject(projectId))
            await cache.RemoveAsync(key, ct);

        // TaskCount у проекта изменился
        await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);

        // Сессии задачи стали «без проекта» (FK SetNull) — статистика изменилась
        await CacheKeys.InvalidateStats(cache, ct);

        return true;
    }
}