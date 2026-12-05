namespace FocusBoard.Server.Domain;

public enum SessionMode
{
    Focus,
    ShortBreak,
    LongBreak
}

public enum SessionStatus
{
    Running,
    Completed,
    Interrupted,
    Skipped
}
public enum WeekStartDay
{
    Monday,
    Saturday,
    Sunday
}