namespace FocusBoard.Server.Domain;

public class UserSettings
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int FocusDurationMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int SessionsBeforeLongBreak { get; set; } = 4;

    public bool AutoStartBreak { get; set; }
    public bool AutoStartNextFocus { get; set; }
    public WeekStartDay WeekStartDay { get; set; } = WeekStartDay.Monday;
    public bool ShowCat { get; set; } = true;
    public int BellVolume { get; set; } = 60;
}