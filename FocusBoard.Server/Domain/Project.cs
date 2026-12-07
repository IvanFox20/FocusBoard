namespace FocusBoard.Server.Domain
{
    public class Project
    {
        public int Id { get; set; }
        public string  Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#6366f1";
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public List<TaskItem> Tasks { get; set; } = new();
        public List<Tag> Tags { get; set; } = new();
        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
