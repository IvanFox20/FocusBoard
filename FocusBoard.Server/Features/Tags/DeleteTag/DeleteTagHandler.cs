using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.DeleteTag;

public class DeleteTagHandler(AppDbContext db, HybridCache cache)
{
    public async Task<bool> Handle(int userId, int id, CancellationToken ct)
    {
        var tag = await db.Tags
            .Include(t => t.Tasks)
            .Include(t => t.Projects)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (tag is null) return false;

        // Явно очищаем join-таблицы — иначе SQLite упадёт с FK
        tag.Tasks.Clear();
        tag.Projects.Clear();

        db.Tags.Remove(tag);
        await db.SaveChangesAsync(ct);

        var allProjectIds = await db.Projects.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.Id)
            .ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, userId, allProjectIds, ct);

        foreach (var pid in allProjectIds)
            foreach (var key in CacheKeys.AllTaskKeysForProject(userId, pid))
                await cache.RemoveAsync(key, ct);

        return true;
    }
}