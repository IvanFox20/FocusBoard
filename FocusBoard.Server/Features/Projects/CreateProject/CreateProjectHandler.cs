using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.CreateProject
{
    public class CreateProjectHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<ProjectDto> Handle(CreateProjectRequest request, CancellationToken ct)
        {
            var project = new Project
            {
                Name = request.Name.Trim(),
                Color = request.Color
            };

            db.Projects.Add(project);
            await db.SaveChangesAsync(ct);

            await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);

            return new ProjectDto(project.Id, project.Name, project.Color);
        }
    }
}
