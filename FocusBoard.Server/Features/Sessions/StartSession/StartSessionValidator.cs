using FluentValidation;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public class StartSessionValidator : AbstractValidator<StartSessionRequest>
{
    public StartSessionValidator()
    {
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.TaskItemId)
            .GreaterThan(0)
            .When(x => x.TaskItemId.HasValue);

        // TaskItemId не обязателен: фокус можно запустить без задачи.
    }
}