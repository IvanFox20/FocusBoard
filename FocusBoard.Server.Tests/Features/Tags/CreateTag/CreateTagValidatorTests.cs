using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Tags.CreateTag;

namespace FocusBoard.Server.Tests.Features.Tags.CreateTag;

public class CreateTagValidatorTests
{
    private readonly CreateTagValidator _validator = new();

    [Theory]
    [InlineData("", "#6366f1")]
    [InlineData("   ", "#6366f1")]
    [InlineData("Valid", "not-hex")]
    [InlineData("Valid", "#6366f")]
    [InlineData("Valid", "6366f1")]
    [InlineData("Valid", "#GGGGGG")]
    public void Should_fail_for_invalid_name_or_color(string name, string color)
    {
        var request = new CreateTagRequest(name, color, false, new List<int>());
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void Should_fail_when_name_exceeds_50_chars()
    {
        var longName = new string('a', 51);
        var result = _validator.TestValidate(
            new CreateTagRequest(longName, "#6366f1", false, new List<int>()));
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_fail_for_duplicate_project_ids()
    {
        var result = _validator.TestValidate(
            new CreateTagRequest("Valid", "#6366f1", false, new List<int> { 1, 1 }));
        result.ShouldHaveValidationErrorFor(x => x.ProjectIds);
    }

    [Fact]
    public void Should_fail_for_non_positive_project_id()
    {
        var result = _validator.TestValidate(
            new CreateTagRequest("Valid", "#6366f1", false, new List<int> { 0 }));
        result.ShouldHaveValidationErrors();
    }

    [Fact]
    public void Should_pass_for_global_tag()
    {
        var result = _validator.TestValidate(
            new CreateTagRequest("Работа", "#6366f1", true, new List<int>()));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_pass_for_tag_with_multiple_projects()
    {
        var result = _validator.TestValidate(
            new CreateTagRequest("Работа", "#6366f1", false, new List<int> { 1, 2, 3 }));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_pass_for_empty_tag_without_projects()
    {
        var result = _validator.TestValidate(
            new CreateTagRequest("Одинокий", "#6366f1", false, new List<int>()));
        result.ShouldNotHaveAnyValidationErrors();
    }
}