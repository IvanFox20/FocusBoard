namespace FocusBoard.Server.Domain;

public class PomodoroSession
{
    public int Id { get; set; }

    // Nullable: перерыв может быть без задачи
    public int? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }

    public SessionMode Mode { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Running;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }

    // Снимок длительности на момент старта (настройки могли измениться)
    public int PlannedDurationSeconds { get; set; }

    // Фактическая длительность: заполняется при complete/interrupt
    public int? ActualDurationSeconds { get; set; }
}