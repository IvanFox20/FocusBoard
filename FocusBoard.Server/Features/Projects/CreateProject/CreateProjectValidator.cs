using FluentValidation;

namespace FocusBoard.Server.Features.Projects.CreateProject
{
    public class CreateProjectValidator : AbstractValidator<CreateProjectRequest>
    {
        public CreateProjectValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Color).Matches("^#([0-9A-Fa-f]{6})$")
                .WithMessage("Цвет должен быть в формате #RRGGBB.");
        }
    }
}
