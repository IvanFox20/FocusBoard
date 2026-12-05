using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.DeleteProject;

public class DeleteProjectHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int id, CancellationToken ct)
    {
        var project = await db.Projects.FindAsync([id], ct);
        if (project is null) return false;

        // Собираем id задач проекта ДО удаления — нужно для инвалидации кэша
        var taskIds = await db.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == id)
            .Select(t => t.Id)
            .ToListAsync(ct);

        db.Projects.Remove(project);   // каскадно удалит задачи, их теги и join-записи
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
        await cache.RemoveAsync(CacheKeys.ProjectById(id), ct);

        // Кэши задач проекта (все варианты фильтров)
        foreach (var key in CacheKeys.AllTaskKeysForProject(id))
            await cache.RemoveAsync(key, ct);

        // Теги проекта (если были) удалены каскадно
        await cache.RemoveAsync(CacheKeys.TagsAll, ct);
        await cache.RemoveAsync(CacheKeys.TagsByProject(id), ct);

        // Сессии удалённых задач: FK SetNull → TaskItemId = null.
        // Значит, статистика изменилась — «Без проекта» стало больше.
        await CacheKeys.InvalidateStats(cache, ct);

        return true;
    }
}