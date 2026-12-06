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

        db.Projects.Remove(project);
        // Каскадно удалятся:
        //   - Tasks проекта
        //   - TagProject (join) — сами теги остаются в таблице Tags
        //   - TagTaskItem (join) — для задач проекта
        //   - PomodoroSessions задач: FK SetNull → TaskItemId = null
        await db.SaveChangesAsync(ct);

        // ── Инвалидация кэшей проектов ─────────────────────────────
        await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
        await cache.RemoveAsync(CacheKeys.ProjectById(id), ct);

        // ── Кэши задач проекта ─────────────────────────────────────
        foreach (var key in CacheKeys.AllTaskKeysForProject(id))
            await cache.RemoveAsync(key, ct);

        // ── Кэши тегов ─────────────────────────────────────────────
        // Теги не удалены — но изменились:
        //   - TagProject: у некоторых тегов больше нет этого проекта
        //   - Тег мог остаться без проектов (стал «пустым», недоступным)
        // Инвалидируем все ключи тегов, потому что не отслеживаем,
        // какие именно теги были привязаны к проекту.
        var allProjectIds = await db.Projects.AsNoTracking()
            .Select(p => p.Id)
            .ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, allProjectIds, ct);

        // ── Статистика ─────────────────────────────────────────────
        // Сессии удалённых задач получили TaskItemId = null →
        // в статистике переехали в «Без проекта».
        await CacheKeys.InvalidateStats(cache, ct);

        return true;
    }
}