using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.UpdateTask;

public record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskItemPriority Priority,
    TaskItemStatus Status,
    int? EstimateMinutes,
    int SortOrder,
    List<int> TagIds);