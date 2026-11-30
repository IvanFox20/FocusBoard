using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.GetTasks
{
    public record GetTasksRequest(int? ProjectId, TaskItemStatus? Status);
}
