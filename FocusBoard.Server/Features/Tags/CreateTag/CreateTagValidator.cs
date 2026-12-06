using FluentValidation;

namespace FocusBoard.Server.Features.Tags.CreateTag;

public class CreateTagValidator : AbstractValidator<CreateTagRequest>
{
    public CreateTagValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Color).Matches("^#([0-9A-Fa-f]{6})$");
        RuleForEach(x => x.ProjectIds).GreaterThan(0);
        RuleFor(x => x.ProjectIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("ProjectIds не должен содержать дубликаты.");
    }
}