using FluentValidation.TestHelper;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.CreateTask;

namespace FocusBoard.Server.Tests.Features.Tasks.CreateTask;

public class CreateTaskValidatorTests
{
    private readonly CreateTaskValidator _validator = new();

    [Theory]
    [InlineData("", 1)]
    [InlineData("   ", 1)]
    [InlineData("Задача", 0)]
    [InlineData("Задача", -1)]
    public void Should_fail_for_invalid_title_or_project(string title, int projectId)
    {
        var request = new CreateTaskRequest(
            title, null, TaskItemPriority.Medium, null, projectId,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        if (string.IsNullOrWhiteSpace(title))
            result.ShouldHaveValidationErrorFor(x => x.Title);
        if (projectId <= 0)
            result.ShouldHaveValidationErrorFor(x => x.ProjectId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Should_fail_for_non_positive_estimate(int estimate)
    {
        var request = new CreateTaskRequest(
            "Задача", null, TaskItemPriority.Medium, estimate, 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.EstimateMinutes);
    }

    [Fact]
    public void Should_pass_when_estimate_is_null()
    {
        var request = new CreateTaskRequest(
            "Задача", null, TaskItemPriority.Medium, null, 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_fail_for_invalid_priority_enum()
    {
        var request = new CreateTaskRequest(
            "Задача", null, (TaskItemPriority)999, null, 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Priority);
    }

    [Fact]
    public void Should_pass_for_valid_request_with_tags()
    {
        var request = new CreateTaskRequest(
            "Прочитать главу", "Описание", TaskItemPriority.High, 3, 1,
            TagIds: new List<int> { 1, 2 });

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_pass_for_valid_request_without_tags()
    {
        var request = new CreateTaskRequest(
            "Прочитать главу", "Описание", TaskItemPriority.High, 3, 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_fail_for_duplicate_tag_ids()
    {
        var request = new CreateTaskRequest(
            "Задача", null, TaskItemPriority.Medium, null, 1,
            TagIds: new List<int> { 1, 1 });

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.TagIds);
    }

    [Fact]
    public void Should_fail_for_non_positive_tag_id()
    {
        var request = new CreateTaskRequest(
            "Задача", null, TaskItemPriority.Medium, null, 1,
            TagIds: new List<int> { 0 });

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrors();
    }
}