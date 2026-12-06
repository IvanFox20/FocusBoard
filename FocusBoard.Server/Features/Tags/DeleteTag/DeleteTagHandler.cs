using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.DeleteTag;

public class DeleteTagHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int id, CancellationToken ct)
    {
        var tag = await db.Tags.FindAsync([id], ct);
        if (tag is null) return false;

        db.Tags.Remove(tag);   // cascade удалит TagProject и TagTaskItem
        await db.SaveChangesAsync(ct);

        var allProjectIds = await db.Projects.AsNoTracking()
            .Select(p => p.Id).ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, allProjectIds, ct);

        // Задачи, у которых был тег — инвалидировать кэши задач
        foreach (var pid in allProjectIds)
            foreach (var key in CacheKeys.AllTaskKeysForProject(pid))
                await cache.RemoveAsync(key, ct);

        return true;
    }
}