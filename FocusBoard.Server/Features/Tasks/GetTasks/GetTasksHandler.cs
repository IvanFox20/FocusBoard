using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.GetTasks;

public class GetTasksHandler(AppDbContext db, HybridCache cache)
{
    public async Task<List<TaskItemDto>> Handle(
        int userId,
        GetTasksRequest request,
        CancellationToken ct)
    {
        var cacheKey = CacheKeys.Tasks(userId, request.ProjectId, request.Status);

        return await cache.GetOrCreateAsync(cacheKey, async token =>
        {
            var query = db.Tasks
                .AsNoTracking()
                .Where(t => t.Project.UserId == userId);

            if (request.ProjectId.HasValue)
                query = query.Where(t => t.ProjectId == request.ProjectId.Value);
            if (request.Status.HasValue)
                query = query.Where(t => t.Status == request.Status.Value);

            return await query
                .OrderBy(t => t.SortOrder)
                .ThenByDescending(t => t.Id)  
                .Select(t => new TaskItemDto(
                    t.Id,
                    t.Title,
                    t.Description,
                    t.Priority,
                    t.Status,
                    t.EstimateMinutes,
                    t.PomodoroSessions
                        .Where(s => s.Mode == SessionMode.Focus
                                    && s.Status != SessionStatus.Running
                                    && s.ActualDurationSeconds != null)
                        .Sum(s => (int?)s.ActualDurationSeconds ?? 0),
                    t.PomodoroSessions
                        .Count(s => s.Mode == SessionMode.Focus
                                    && s.Status == SessionStatus.Completed),
                    t.SortOrder,
                    t.ProjectId,
                    t.Tags
                        .Select(tag => new TagDto(tag.Id, tag.Name, tag.Color, tag.IsGlobal))
                        .ToList()))
                .ToListAsync(token);
        }, cancellationToken: ct);
    }
}