using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.GetProjects
{
    public class GetProjectsHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<List<ProjectDto>> Handle(CancellationToken ct)
        {
            return await cache.GetOrCreateAsync(
                CacheKeys.ProjectsAll,
                async token => await db.Projects
                    .AsNoTracking()
                    .OrderBy(p => p.Name)
                    .Select(p => new ProjectDto(p.Id, p.Name, p.Color, p.Tasks.Count))
                    .ToListAsync(token),
                cancellationToken: ct);
        }
    }
}
