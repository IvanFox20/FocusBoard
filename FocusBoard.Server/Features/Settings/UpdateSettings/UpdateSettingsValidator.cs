using FluentValidation;

namespace FocusBoard.Server.Features.Settings.UpdateSettings;

public class UpdateSettingsValidator : AbstractValidator<UpdateSettingsRequest>
{
    public UpdateSettingsValidator()
    {
        RuleFor(x => x.FocusDurationMinutes).InclusiveBetween(1, 180);
        RuleFor(x => x.ShortBreakMinutes).InclusiveBetween(1, 60);
        RuleFor(x => x.LongBreakMinutes).InclusiveBetween(1, 120);
        RuleFor(x => x.SessionsBeforeLongBreak).InclusiveBetween(1, 12);
        RuleFor(x => x.BellVolume).InclusiveBetween(0, 100);
        RuleFor(x => x.WeekStartDay).IsInEnum(); 
    }
}