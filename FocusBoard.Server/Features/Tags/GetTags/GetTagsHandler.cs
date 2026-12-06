using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tags.GetTags;

public class GetTagsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<List<TagDto>> Handle(
        int? projectId,
        bool all,
        CancellationToken ct)
    {
        // Режим «показать всё» — для страницы управления тегами.
        // Кэшировать отдельно, чтобы не путать с projectId-фильтрами.
        if (all)
        {
            return await cache.GetOrCreateAsync(
                CacheKeys.TagsAll,
                async token => await db.Tags
                    .AsNoTracking()
                    .OrderBy(t => t.Name)
                    .Select(t => new TagDto(
                        t.Id,
                        t.Name,
                        t.Color,
                        t.IsGlobal,
                        t.Projects.Select(p => p.Id).ToList()))
                    .ToListAsync(token),
                cancellationToken: ct);
        }

        var cacheKey = CacheKeys.TagsByProject(projectId);

        return await cache.GetOrCreateAsync(cacheKey, async token =>
        {
            var query = db.Tags.AsNoTracking();

            if (projectId.HasValue)
            {
                // Глобальные + привязанные к проекту
                query = query.Where(t =>
                    t.IsGlobal || t.Projects.Any(p => p.Id == projectId.Value));
            }
            else
            {
                // Только глобальные
                query = query.Where(t => t.IsGlobal);
            }

            return await query
                .OrderByDescending(t => t.IsGlobal)
                .ThenBy(t => t.Name)
                .Select(t => new TagDto(
                    t.Id,
                    t.Name,
                    t.Color,
                    t.IsGlobal,
                    t.Projects.Select(p => p.Id).ToList()))
                .ToListAsync(token);
        }, cancellationToken: ct);
    }
}