using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.DeleteProject
{
    public class DeleteProjectHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<bool> Handle(int id, CancellationToken ct)
        {
            var project = await db.Projects.FindAsync([id], ct);
            if (project is null) return false;

            db.Projects.Remove(project);
            await db.SaveChangesAsync(ct);

            await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
            await cache.RemoveAsync(CacheKeys.ProjectById(id), ct);

            foreach (var key in CacheKeys.AllTaskKeysForProject(id))
                await cache.RemoveAsync(key, ct);

            return true;
        }
    }
}
