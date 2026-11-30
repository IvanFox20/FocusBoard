using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.CreateTask
{
    public record CreateTaskRequest(
    string Title,
    string? Description,
    TaskItemPriority Priority,
    int? EstimatePomodoros,
    int ProjectId);
}
