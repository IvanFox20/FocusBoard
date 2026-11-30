using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.EntityFrameworkCore;
using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.GetTasks
{
    public class GetTasksHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<List<TaskItemDto>> Handle(GetTasksRequest request, CancellationToken ct)
        {
            var cacheKey = CacheKeys.Tasks(request.ProjectId, request.Status);

            return await cache.GetOrCreateAsync(cacheKey, async token =>
            {
                var query = db.Tasks.AsNoTracking();

                if (request.ProjectId.HasValue)
                    query = query.Where(t => t.ProjectId == request.ProjectId.Value);
                if (request.Status.HasValue)
                    query = query.Where(t => t.Status == request.Status.Value);

                return await query
                    .OrderBy(t => t.SortOrder)
                    .ThenByDescending(t => t.CreatedAt)
                    .Select(t => new TaskItemDto(
                        t.Id, t.Title, t.Description, t.Priority,
                        t.Status, t.EstimatePomodoros, t.SortOrder, t.ProjectId))
                    .ToListAsync(token);
            }, cancellationToken: ct);
        }
    }
}
