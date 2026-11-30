namespace FocusBoard.Server.Domain
{
    public class Project
    {
        public int Id { get; set; }
        public string  Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#6366f1";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public List<TaskItem> Tasks { get; set; } = new();
    }
}
