using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.GetProjects;

public class GetProjectsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<List<ProjectDto>> Handle(int userId, CancellationToken ct)
    {
        var cacheKey = CacheKeys.ProjectsAll(userId);

        return await cache.GetOrCreateAsync(cacheKey, async token =>
        {
            return await db.Projects
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.Name)
                .Select(p => new ProjectDto(p.Id, p.Name, p.Color, p.Tasks.Count))
                .ToListAsync(token);
        }, cancellationToken: ct);
    }
}