namespace FocusBoard.Server.Domain;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<Project> Projects { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
    public List<PomodoroSession> Sessions { get; set; } = new();
    public UserSettings? Settings { get; set; }
}