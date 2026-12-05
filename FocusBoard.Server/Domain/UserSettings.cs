namespace FocusBoard.Server.Domain;

public class UserSettings
{
    // Пока singleton: одна запись с Id = 1.
    // Когда появится auth — добавим UserId и связь 1—1.
    public int Id { get; set; } = 1;

    public int FocusDurationMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int SessionsBeforeLongBreak { get; set; } = 4;

    public bool AutoStartBreak { get; set; }
    public bool AutoStartNextFocus { get; set; }
    public WeekStartDay WeekStartDay { get; set; } = WeekStartDay.Monday;
    public bool ShowCat { get; set; } = true;

}