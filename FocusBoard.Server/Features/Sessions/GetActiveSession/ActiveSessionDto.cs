using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public record ActiveSessionDto(
    int Id,
    int? TaskItemId,
    SessionMode Mode,
    DateTimeOffset StartedAt,
    DateTimeOffset? PausedAt,
    int TotalPausedSeconds,
    int PlannedDurationSeconds,
    int RemainingSeconds,
    int ElapsedSeconds);