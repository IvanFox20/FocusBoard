using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Projects.UpdateProject;

public class UpdateProjectHandler(AppDbContext db, HybridCache cache)
{
    public async Task<ProjectDto?> Handle(
        int userId,
        int id,
        UpdateProjectRequest request,
        CancellationToken ct)
    {
        var project = await db.Projects
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, ct);
        if (project is null) return null;

        project.Name = request.Name.Trim();
        project.Color = request.Color;

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.ProjectsAll(userId), ct);
        await cache.RemoveAsync(CacheKeys.ProjectById(userId, id), ct);

        return new ProjectDto(project.Id, project.Name, project.Color);
    }
}