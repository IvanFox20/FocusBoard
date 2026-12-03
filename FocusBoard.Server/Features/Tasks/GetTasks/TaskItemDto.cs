using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.GetTasks
{
    public record TaskItemDto(
    int Id,
    string Title,
    string? Description,
    TaskItemPriority Priority,
    TaskItemStatus Status,
    int? EstimateMinutes,
	int TrackedMinutes, 
	int CompletedSessionsCount,  
	int SortOrder,
    int ProjectId);
}
