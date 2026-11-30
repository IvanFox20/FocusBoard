using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Common
{
    public static class CacheKeys
    {
        // Проекты
        public const string ProjectsAll = "projects:all";
        public static string ProjectById(int id) => $"projects:id={id}";

        // Задачи
        public const string TasksAny = "tasks:project=any:status=any";

        public static string Tasks(int? projectId, TaskItemStatus? status)
            => $"tasks:project={projectId?.ToString() ?? "any"}:status={status?.ToString() ?? "any"}";

        // Все ключи задач для конкретного проекта — для инвалидации после мутаций
        public static IEnumerable<string> AllTaskKeysForProject(int projectId)
        {
            yield return $"tasks:project={projectId}:status=any";
            foreach (var status in Enum.GetValues<TaskItemStatus>())
                yield return $"tasks:project={projectId}:status={status}";
            yield return "tasks:project=any:status=any";
            foreach (var status in Enum.GetValues<TaskItemStatus>())
                yield return $"tasks:project=any:status={status}";
        }
    }
}
