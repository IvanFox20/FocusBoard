using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.UpdateTask;

public class UpdateTaskHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TaskItemDto?> Handle(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await db.Tasks.FindAsync([id], ct);
        if (task is null) return null;

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Priority = request.Priority;
        task.EstimateMinutes = request.EstimateMinutes;
        task.SortOrder = request.SortOrder;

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
        await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);

        // Вычислить прогресс: сумма секунд по завершённым Focus-сессиям
        var (trackedSeconds, completedCount) = await GetProgress(task.Id, ct);

        return new TaskItemDto(
            task.Id, task.Title, task.Description, task.Priority,
            task.Status, task.EstimateMinutes,
            trackedSeconds, completedCount,
            task.SortOrder, task.ProjectId);
    }

    private async Task<(int TrackedSeconds, int CompletedCount)> GetProgress(
        int taskId, CancellationToken ct)
    {
        var sessions = await db.PomodoroSessions
            .AsNoTracking()
            .Where(s => s.TaskItemId == taskId
                        && s.Mode == SessionMode.Focus
                        && s.Status != SessionStatus.Running)
            .ToListAsync(ct);

        var trackedSeconds = sessions
            .Where(s => s.ActualDurationSeconds != null)
            .Sum(s => s.ActualDurationSeconds!.Value);

        var completedCount = sessions
            .Count(s => s.Status == SessionStatus.Completed);

        return (trackedSeconds, completedCount);
    }
}