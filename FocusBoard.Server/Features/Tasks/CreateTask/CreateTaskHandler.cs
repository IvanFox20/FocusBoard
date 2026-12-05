using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Features.Tasks.CreateTask
{
    public class CreateTaskHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<TaskItemDto?> Handle(CreateTaskRequest request, CancellationToken ct)
        {
            var projectExists = await db.Projects.AnyAsync(p => p.Id == request.ProjectId, ct);
            if (!projectExists) return null;

            var maxSort = await db.Tasks
                .Where(t => t.ProjectId == request.ProjectId)
                .MaxAsync(t => (int?)t.SortOrder, ct) ?? 0;

            var task = new TaskItem
            {
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                Priority = request.Priority,
                EstimateMinutes = request.EstimateMinutes,
                ProjectId = request.ProjectId,
                SortOrder = maxSort + 1
            };

            db.Tasks.Add(task);
            await db.SaveChangesAsync(ct);

            await InvalidateCache(cache, request.ProjectId, ct);

            return new TaskItemDto(
                task.Id, task.Title, task.Description, task.Priority,
                task.Status, task.EstimateMinutes,
                TrackedSeconds: 0,
                CompletedSessionsCount: 0,
                task.SortOrder, task.ProjectId);
        }

        private static async Task InvalidateCache(
            HybridCache cache, int projectId, CancellationToken ct)
        {
            // Задачи проекта изменились
            foreach (var key in CacheKeys.AllTaskKeysForProject(projectId))
                await cache.RemoveAsync(key, ct);

            // TaskCount у проекта изменился — инвалидируем список проектов
            await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
        }
    }
}
