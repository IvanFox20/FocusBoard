using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.CreateTag;

public class CreateTagHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TagDto?> Handle(
        int userId,
        CreateTagRequest request,
        CancellationToken ct)
    {
        var trimmed = request.Name.Trim();

        // Уникальность имени в рамках пользователя
        if (await db.Tags.AnyAsync(t => t.UserId == userId && t.Name == trimmed, ct))
            return null;

        var distinctProjectIds = request.IsGlobal
            ? new List<int>()
            : request.ProjectIds.Distinct().ToList();

        // Проекты: только этого пользователя
        var projects = await db.Projects
            .Where(p => distinctProjectIds.Contains(p.Id) && p.UserId == userId)
            .ToListAsync(ct);

        if (projects.Count != distinctProjectIds.Count) return null;

        var tag = new Tag
        {
            Name = trimmed,
            Color = request.Color,
            IsGlobal = request.IsGlobal,
            UserId = userId,
            Projects = projects
        };

        db.Tags.Add(tag);
        await db.SaveChangesAsync(ct);

        var allProjectIds = await db.Projects.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.Id)
            .ToListAsync(ct);
        await CacheKeys.InvalidateAllTags(cache, userId, allProjectIds, ct);

        return new TagDto(
            tag.Id, tag.Name, tag.Color, tag.IsGlobal,
            tag.Projects.Select(p => p.Id).ToList());
    }
}