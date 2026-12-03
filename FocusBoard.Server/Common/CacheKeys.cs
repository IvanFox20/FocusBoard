using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Common;

public static class CacheKeys
{
    // Projects 
    public const string ProjectsAll = "projects:all";
    public static string ProjectById(int id) => $"projects:id={id}";

    // Tasks 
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

    // Sessions 
    public const string SessionsActive = "sessions:active";

    // Settings 
    public const string SettingsCurrent = "settings:current";
}