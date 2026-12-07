using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.UpdateTag;

public class UpdateTagHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TagDto?> Handle(
        int userId,
        int id,
        UpdateTagRequest request,
        CancellationToken ct)
    {
        var tag = await db.Tags
            .Include(t => t.Projects)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (tag is null) return null;

        var trimmed = request.Name.Trim();

        if (await db.Tags.AnyAsync(
                t => t.UserId == userId && t.Name == trimmed && t.Id != id, ct))
            return null;

        var distinctProjectIds = request.IsGlobal
            ? new List<int>()
            : request.ProjectIds.Distinct().ToList();

        var projects = await db.Projects
            .Where(p => distinctProjectIds.Contains(p.Id) && p.UserId == userId)
            .ToListAsync(ct);

        if (projects.Count != distinctProjectIds.Count) return null;

        tag.Name = trimmed;
        tag.Color = request.Color;
        tag.IsGlobal = request.IsGlobal;

        tag.Projects.Clear();
        foreach (var p in projects) tag.Projects.Add(p);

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