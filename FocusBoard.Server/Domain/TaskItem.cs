namespace FocusBoard.Server.Domain
{
    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TaskItemPriority Priority { get; set; } = TaskItemPriority.Medium;
        public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;
        public int? EstimateMinutes { get; set; }
        public int SortOrder { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? CompletedAt { get; set; }
        public List<PomodoroSession> PomodoroSessions { get; set; } = new();
        public List<Tag> Tags { get; set; } = new();
    }
}
