using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.UpdateTask
{
    public class UpdateTaskHandler(AppDbContext db, HybridCache cache)
    {
        public async Task<TaskItemDto?> Handle(int id, UpdateTaskRequest request, CancellationToken ct)
        {
            var task = await db.Tasks.FindAsync([id], ct);
            if (task is null) return null;

            task.Title = request.Title.Trim();
            task.Description = request.Description?.Trim();
            task.Priority = request.Priority;
            task.EstimatePomodoros = request.EstimatePomodoros;
            task.SortOrder = request.SortOrder;

            // Смена статуса — пока в хендлере; позже переедет в task.Complete() / task.Reopen()
            if (task.Status != request.Status)
            {
                task.Status = request.Status;
                task.CompletedAt = request.Status == TaskItemStatus.Done
                    ? DateTime.UtcNow
                    : null;
            }

            await db.SaveChangesAsync(ct);

            foreach (var key in CacheKeys.AllTaskKeysForProject(task.ProjectId))
                await cache.RemoveAsync(key, ct);

            // На случай, если ProjectDto в будущем начнёт содержать CompletedCount/LastActivityAt
            await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);

            return new TaskItemDto(
                task.Id, task.Title, task.Description, task.Priority,
                task.Status, task.EstimatePomodoros, task.SortOrder, task.ProjectId);
        }
    }
}
