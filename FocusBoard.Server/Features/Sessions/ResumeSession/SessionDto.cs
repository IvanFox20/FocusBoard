using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Sessions.ResumeSession
{
    public record SessionDto(
    int Id,
    int? TaskItemId,
    SessionMode Mode,
    SessionStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset? PausedAt,
    int TotalPausedSeconds,
    int PlannedDurationSeconds,
    int? ActualDurationSeconds);
}
