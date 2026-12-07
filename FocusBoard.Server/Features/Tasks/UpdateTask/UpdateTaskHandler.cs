using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.UpdateTask;

public class UpdateTaskHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TaskItemDto?> Handle(
        int userId,
        int id,
        UpdateTaskRequest request,
        CancellationToken ct)
    {
        var task = await db.Tasks
            .Include(t => t.Tags)
            .FirstOrDefaultAsync(t => t.Id == id && t.Project.UserId == userId, ct);
        if (task is null) return null;

        // Теги — только пользователя и только доступные в проекте задачи
        var tags = await db.Tags
            .Include(t => t.Projects)
            .Where(t => request.TagIds.Contains(t.Id) && t.UserId == userId)
            .ToListAsync(ct);

        if (tags.Count != request.TagIds.Count) return null;

        var invalid = tags.FirstOrDefault(t =>
            !t.IsGlobal && !t.Projects.Any(p => p.Id == task.ProjectId));
        if (invalid is not null) return null;

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Priority = request.Priority;
        task.EstimateMinutes = request.EstimateMinutes;
        task.SortOrder = request.SortOrder;

        if (task.Status != request.Status)
        {
            task.Status = request.Status;
            task.CompletedAt = request.Status == TaskItemStatus.Done
                ? DateTimeOffset.UtcNow
                : null;
        }

        task.Tags.Clear();
        foreach (var tag in tags) task.Tags.Add(tag);

        await db.SaveChangesAsync(ct);

        await InvalidateCache(cache, userId, task.ProjectId, ct);

        var (trackedSeconds, completedCount) = await GetProgress(task.Id, ct);

        return new TaskItemDto(
            task.Id, task.Title, task.Description, task.Priority,
            task.Status, task.EstimateMinutes,
            trackedSeconds, completedCount,
            task.SortOrder, task.ProjectId,
            task.Tags
                .Select(t => new TagDto(t.Id, t.Name, t.Color, t.IsGlobal))
                .ToList());
    }

    private static async Task InvalidateCache(
        HybridCache cache, int userId, int projectId, CancellationToken ct)
    {
        foreach (var key in CacheKeys.AllTaskKeysForProject(userId, projectId))
            await cache.RemoveAsync(key, ct);

        await cache.RemoveAsync(CacheKeys.ProjectsAll(userId), ct);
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