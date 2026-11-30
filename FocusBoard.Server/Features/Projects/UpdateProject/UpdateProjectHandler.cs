using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.UpdateProject
{
    public class UpdateProjectHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<ProjectDto?> Handle(int id, UpdateProjectRequest request, CancellationToken ct)
        {
            var project = await db.Projects.FindAsync([id], ct);
            if (project is null) return null;

            project.Name = request.Name.Trim();
            project.Color = request.Color;

            await db.SaveChangesAsync(ct);

            await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
            await cache.RemoveAsync(CacheKeys.ProjectById(id), ct);

            return new ProjectDto(project.Id, project.Name, project.Color);
        }
    }
}
