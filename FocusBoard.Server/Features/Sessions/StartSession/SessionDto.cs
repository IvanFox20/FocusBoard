using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public record SessionDto(
    int Id,
    int? TaskItemId,
    SessionMode Mode,
    SessionStatus Status,
    DateTime StartedAt,
    DateTime? EndedAt,
    int PlannedDurationSeconds,
    int? ActualDurationSeconds);