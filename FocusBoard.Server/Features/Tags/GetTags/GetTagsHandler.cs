using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.GetTags;

public class GetTagsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<List<TagDto>> Handle(
        int userId,
        int? projectId,
        bool all,
        CancellationToken ct)
    {
        if (all)
        {
            return await cache.GetOrCreateAsync(
                CacheKeys.TagsAll(userId),
                async token => await db.Tags
                    .AsNoTracking()
                    .Where(t => t.UserId == userId)
                    .OrderBy(t => t.Name)
                    .Select(t => new TagDto(
                        t.Id, t.Name, t.Color, t.IsGlobal,
                        t.Projects.Select(p => p.Id).ToList()))
                    .ToListAsync(token),
                cancellationToken: ct);
        }

        var cacheKey = CacheKeys.TagsByProject(userId, projectId);

        return await cache.GetOrCreateAsync(cacheKey, async token =>
        {
            var query = db.Tags
                .AsNoTracking()
                .Where(t => t.UserId == userId);

            if (projectId.HasValue)
            {
                query = query.Where(t =>
                    t.IsGlobal || t.Projects.Any(p => p.Id == projectId.Value));
            }
            else
            {
                query = query.Where(t => t.IsGlobal);
            }

            return await query
                .OrderByDescending(t => t.IsGlobal)
                .ThenBy(t => t.Name)
                .Select(t => new TagDto(
                    t.Id, t.Name, t.Color, t.IsGlobal,
                    t.Projects.Select(p => p.Id).ToList()))
                .ToListAsync(token);
        }, cancellationToken: ct);
    }
}