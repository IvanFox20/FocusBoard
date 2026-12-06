using FocusBoard.Server.Domain;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Common;

public static class CacheKeys
{
    // ============================================================
    // Проекты
    // ============================================================

    public const string ProjectsAll = "projects:all";
    public static string ProjectById(int id) => $"projects:id={id}";

    // ============================================================
    // Задачи
    // ============================================================

    public static string Tasks(int? projectId, TaskItemStatus? status)
        => $"tasks:project={projectId?.ToString() ?? "any"}:status={status?.ToString() ?? "any"}";

    public static IEnumerable<string> AllTaskKeysForProject(int projectId)
    {
        yield return "tasks:project=any:status=any";
        yield return $"tasks:project={projectId}:status=any";

        foreach (var status in Enum.GetValues<TaskItemStatus>())
        {
            yield return $"tasks:project=any:status={status}";
            yield return $"tasks:project={projectId}:status={status}";
        }
    }

    // ============================================================
    // Сессии
    // ============================================================

    public const string SessionsActive = "sessions:active";

    // ============================================================
    // Настройки
    // ============================================================

    public const string SettingsCurrent = "settings:current";

    // ============================================================
    // Теги
    // ============================================================

    public const string TagsAll = "tags:all";
    public static string TagsByProject(int? projectId)
        => $"tags:project={projectId?.ToString() ?? "any"}";

    /// <summary>
    /// Инвалидирует все кэши тегов. Простой и надёжный способ — не
    /// отслеживать, какие проекты затронул тег.
    /// </summary>
    public static async Task InvalidateAllTags(
        HybridCache cache,
        IEnumerable<int> projectIds,
        CancellationToken ct)
    {
        await cache.RemoveAsync(TagsAll, ct);
        await cache.RemoveAsync(TagsByProject(null), ct);
        foreach (var pid in projectIds)
            await cache.RemoveAsync(TagsByProject(pid), ct);
    }

    // ============================================================
    // Статистика
    // ============================================================

    public const string StatsTag = "stats";

    public static string Stats(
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
        return $"stats:{period}:tz={tzOffsetMinutes}:ws={weekStart}:{dateKey}";
    }

    /// <summary>
    /// Инвалидирует все закэшированные варианты статистики.
    /// Вызывать после любой операции, которая меняет фокус-сессии
    /// или настройки, влияющие на бакеты (WeekStartDay).
    /// </summary>
    public static Task InvalidateStats(HybridCache cache, CancellationToken ct = default)
        => cache.RemoveByTagAsync(StatsTag, ct).AsTask();

    // ============================================================
    // Heartbeat
    // ============================================================

    public static readonly TimeSpan HeartbeatStaleThreshold = TimeSpan.FromMinutes(2);
}