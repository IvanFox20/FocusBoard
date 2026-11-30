using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Projects.UpdateProject;

namespace FocusBoard.Server.Tests.Features.Projects.UpdateProject;

public class UpdateProjectValidatorTests
{
    private readonly UpdateProjectValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_fail_for_empty_name(string name)
    {
        var result = _validator.TestValidate(new UpdateProjectRequest(name, "#6366f1"));
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData("not-a-hex")]
    [InlineData("#12345")]
    [InlineData("123456")]
    public void Should_fail_for_invalid_color(string color)
    {
        var result = _validator.TestValidate(new UpdateProjectRequest("Проект", color));
        result.ShouldHaveValidationErrorFor(x => x.Color);
    }

    [Fact]
    public void Should_pass_for_valid_input()
    {
        var result = _validator.TestValidate(new UpdateProjectRequest("Учёба", "#22c55e"));
        result.ShouldNotHaveAnyValidationErrors();
    }
}