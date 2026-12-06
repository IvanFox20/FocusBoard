using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.CreateTag;

public class CreateTagHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TagDto?> Handle(CreateTagRequest request, CancellationToken ct)
    {
        var trimmed = request.Name.Trim();

        // Имя глобально уникально
        if (await db.Tags.AnyAsync(t => t.Name == trimmed, ct))
            return null;

        // Проекты: если IsGlobal — игнорируем ProjectIds
        var distinctProjectIds = request.IsGlobal
            ? new List<int>()
            : request.ProjectIds.Distinct().ToList();

        var projects = await db.Projects
            .Where(p => distinctProjectIds.Contains(p.Id))
            .ToListAsync(ct);

        if (projects.Count != distinctProjectIds.Count) return null;

        var tag = new Tag
        {
            Name = trimmed,
            Color = request.Color,
            IsGlobal = request.IsGlobal,
            Projects = projects
        };

        db.Tags.Add(tag);
        await db.SaveChangesAsync(ct);

        var allProjectIds = await db.Projects.AsNoTracking()
            .Select(p => p.Id).ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, allProjectIds, ct);

        return new TagDto(
            tag.Id, tag.Name, tag.Color, tag.IsGlobal,
            tag.Projects.Select(p => p.Id).ToList());
    }
}