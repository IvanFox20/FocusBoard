namespace FocusBoard.Server.Domain;

public class PomodoroSession
{
    public int Id { get; set; }
    public int? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }

    public SessionMode Mode { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Running;

    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow; 
    public DateTimeOffset? EndedAt { get; set; }
    public DateTimeOffset? PausedAt { get; set; }
    public DateTimeOffset? LastHeartbeatAt { get; set; }
    public int TotalPausedSeconds { get; set; }
    public int PlannedDurationSeconds { get; set; }
    public int? ActualDurationSeconds { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}