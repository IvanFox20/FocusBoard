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
        var task = await db.Tasks
            .Include(t => t.Tags)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return null;

        // 1. Валидация тегов: все существуют и доступны в проекте задачи
        var tags = await db.Tags
            .Include(t => t.Projects)
            .Where(t => request.TagIds.Contains(t.Id))
            .ToListAsync(ct);

        if (tags.Count != request.TagIds.Count) return null;

        // Тег доступен, если он глобальный ИЛИ содержит проект задачи
        var invalid = tags.FirstOrDefault(t =>
            !t.IsGlobal && !t.Projects.Any(p => p.Id == task.ProjectId));
        if (invalid is not null) return null;

        // 2. Обновление полей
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

        // 3. Замена тегов
        task.Tags.Clear();
        foreach (var tag in tags) task.Tags.Add(tag);

        await db.SaveChangesAsync(ct);

        await InvalidateCache(cache, task.ProjectId, ct);

        // 4. Прогресс: сумма секунд по завершённым Focus-сессиям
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
        HybridCache cache, int projectId, CancellationToken ct)
    {
        // Задачи проекта изменились
        foreach (var key in CacheKeys.AllTaskKeysForProject(projectId))
            await cache.RemoveAsync(key, ct);

        // TaskCount у проекта мог не измениться, но статус задачи — да.
        // Инвалидируем для консистентности (например, если в ProjectDto
        // появится CompletedCount).
        await cache.RemoveAsync(CacheKeys.ProjectsAll, ct);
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