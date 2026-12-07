using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Tasks.CreateTask;

public class CreateTaskHandler(AppDbContext db, HybridCache cache)
{
    public async Task<TaskItemDto?> Handle(
        int userId,
        CreateTaskRequest request,
        CancellationToken ct)
    {
        // Проект должен принадлежать пользователю
        var projectExists = await db.Projects
            .AnyAsync(p => p.Id == request.ProjectId && p.UserId == userId, ct);
        if (!projectExists) return null;

        // Теги: должны принадлежать пользователю и быть доступны в проекте
        var tags = await db.Tags
            .Include(t => t.Projects)
            .Where(t => request.TagIds.Contains(t.Id) && t.UserId == userId)
            .ToListAsync(ct);

        if (tags.Count != request.TagIds.Count) return null;

        var invalid = tags.FirstOrDefault(t =>
            !t.IsGlobal && !t.Projects.Any(p => p.Id == request.ProjectId));
        if (invalid is not null) return null;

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
            SortOrder = maxSort + 1,
            Tags = tags
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);

        await InvalidateCache(cache, userId, request.ProjectId, ct);

        return new TaskItemDto(
            task.Id, task.Title, task.Description, task.Priority,
            task.Status, task.EstimateMinutes,
            TrackedSeconds: 0,
            CompletedSessionsCount: 0,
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
}