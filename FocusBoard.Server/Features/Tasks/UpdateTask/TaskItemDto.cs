using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.UpdateTask;

public record TaskItemDto(
    int Id,
    string Title,
    string? Description,
    TaskItemPriority Priority,
    TaskItemStatus Status,
    int? EstimateMinutes,
    int TrackedSeconds,
    int CompletedSessionsCount,
    int SortOrder,
    int ProjectId);