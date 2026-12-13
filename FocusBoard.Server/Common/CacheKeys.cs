using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Common;

public static class CacheKeys
{
    public static string ProjectsAll(int userId)
        => $"projects:user={userId}:all";

    public static string ProjectById(int userId, int id)
        => $"projects:user={userId}:id={id}";

    public static string Tasks(int userId, int? projectId, TaskItemStatus? status)
        => $"tasks:user={userId}:project={projectId?.ToString() ?? "any"}:status={status?.ToString() ?? "any"}";

    public static IEnumerable<string> AllTaskKeysForProject(int userId, int projectId)
    {
        yield return $"tasks:user={userId}:project=any:status=any";
        yield return $"tasks:user={userId}:project={projectId}:status=any";

        foreach (var status in Enum.GetValues<TaskItemStatus>())
        {
            yield return $"tasks:user={userId}:project=any:status={status}";
            yield return $"tasks:user={userId}:project={projectId}:status={status}";
        }
    }

    public static string SessionsActive(int userId)
        => $"sessions:user={userId}:active";

    // v2: в DTO настроек добавлен BellVolume — старые записи кэша не подходят.
    public static string SettingsCurrent(int userId)
        => $"settings:v2:user={userId}";

    public static string TagsAll(int userId)
        => $"tags:user={userId}:all";

    public static string TagsByProject(int userId, int? projectId)
        => $"tags:user={userId}:project={projectId?.ToString() ?? "any"}";

    /// <summary>
    /// Сбрасывает весь кэш тегов пользователя: проще, чем отслеживать,
    /// какие проекты затронуты.
    /// </summary>
    public static async Task InvalidateAllTags(
        HybridCache cache,
        int userId,
        IEnumerable<int> projectIds,
        CancellationToken ct)
    {
        await cache.RemoveAsync(TagsAll(userId), ct);
        await cache.RemoveAsync(TagsByProject(userId, null), ct);
        foreach (var pid in projectIds)
            await cache.RemoveAsync(TagsByProject(userId, pid), ct);
    }

    /// <summary>
    /// Тег всех ключей статистики пользователя: инвалидация не задевает чужие кэши.
    /// </summary>
    public static string StatsTag(int userId)
        => $"stats:user={userId}";

    public static string Stats(
        int userId,
        string period,
        int tzOffsetMinutes,
        WeekStartDay weekStart,
        DateTimeOffset nowLocal)
    {
        var dateKey = period switch
        {
            "month" => nowLocal.ToString("yyyy-MM"),
            "year" => nowLocal.Year.ToString(),
            _ => nowLocal.ToString("yyyy-MM-dd"),
        };
        return $"stats:user={userId}:{period}:tz={tzOffsetMinutes}:ws={weekStart}:{dateKey}";
    }

    /// <summary>
    /// Инвалидирует всю статистику пользователя. Вызывать после изменений
    /// сессий и настроек, влияющих на бакеты (WeekStartDay).
    /// </summary>
    public static Task InvalidateStats(HybridCache cache, int userId, CancellationToken ct = default)
        => cache.RemoveByTagAsync(StatsTag(userId), ct).AsTask();

    public static readonly TimeSpan HeartbeatStaleThreshold = TimeSpan.FromMinutes(2);
}