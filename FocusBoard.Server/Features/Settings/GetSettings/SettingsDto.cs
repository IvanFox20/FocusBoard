using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Settings.GetSettings;

public record SettingsDto(
    int FocusDurationMinutes,
    int ShortBreakMinutes,
    int LongBreakMinutes,
    int SessionsBeforeLongBreak,
    bool AutoStartBreak,
    bool AutoStartNextFocus,
    WeekStartDay WeekStartDay,
    bool ShowCat,
    int BellVolume);