using FluentValidation;

namespace FocusBoard.Server.Features.Tasks.UpdateTask;

public class UpdateTaskValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.EstimateMinutes)
            .GreaterThan(0)
            .When(x => x.EstimateMinutes.HasValue);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);

        RuleForEach(x => x.TagIds).GreaterThan(0);
        RuleFor(x => x.TagIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("TagIds не должен содержать дубликаты.");
    }
}