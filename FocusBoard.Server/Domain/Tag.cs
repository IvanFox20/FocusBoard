namespace FocusBoard.Server.Domain;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#9ca3af";

    /// <summary>
    /// true — глобальный тег (доступен во всех проектах).
    /// false — тег доступен только в проектах из Projects.
    /// Если false и Projects пустой — тег нельзя выдать ни на одну задачу.
    /// </summary>
    public bool IsGlobal { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<Project> Projects { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}