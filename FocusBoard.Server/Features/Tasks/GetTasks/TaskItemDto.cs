using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.GetTasks;

public record TagDto(
    int Id,
    string Name,
    string Color,
    bool IsGlobal);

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
    int ProjectId,
    List<TagDto> Tags);