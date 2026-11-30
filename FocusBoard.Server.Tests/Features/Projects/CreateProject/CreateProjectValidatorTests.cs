using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Projects.CreateProject;

namespace FocusBoard.Server.Tests.Features.Projects.CreateProject;

public class CreateProjectValidatorTests
{
    private readonly CreateProjectValidator _validator = new();

    // Theory — параметризованный тест: один метод, много входов.
    // Если хотя бы один кейс упадёт — тест покажет, какой именно.
    [Theory]
    [InlineData("", "#6366f1", "Name")]              // пустое имя
    [InlineData("   ", "#6366f1", "Name")]           // только пробелы
    [InlineData("Учёба", "not-a-hex", "Color")]      // не hex
    [InlineData("Учёба", "#6366f", "Color")]         // 5 символов вместо 6
    [InlineData("Учёба", "6366f1", "Color")]         // без #
    [InlineData("Учёба", "#GGGGGG", "Color")]        // не hex-символы
    public void Should_have_validation_error(string name, string color, string expectedProperty)
    {
        var result = _validator.TestValidate(new CreateProjectRequest(name, color));

        result.ShouldHaveValidationErrorFor(expectedProperty);
    }

    [Fact] // обычный тест — один кейс
    public void Should_pass_for_valid_input()
    {
        var result = _validator.TestValidate(
            new CreateProjectRequest("Учёба", "#22c55e"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_fail_when_name_exceeds_100_chars()
    {
        var longName = new string('a', 101);

        var result = _validator.TestValidate(
            new CreateProjectRequest(longName, "#6366f1"));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_pass_when_name_exactly_100_chars()
    {
        var exactName = new string('a', 100);

        var result = _validator.TestValidate(
            new CreateProjectRequest(exactName, "#6366f1"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("#000000")]
    [InlineData("#ffffff")]
    [InlineData("#AbCdEf")]   // hex регистронезависим
    public void Should_pass_for_valid_hex_colors(string color)
    {
        var result = _validator.TestValidate(
            new CreateProjectRequest("Проект", color));

        result.ShouldNotHaveAnyValidationErrors();
    }
}