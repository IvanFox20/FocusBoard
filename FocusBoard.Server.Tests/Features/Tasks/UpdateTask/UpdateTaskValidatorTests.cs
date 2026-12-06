using FluentValidation.TestHelper;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Tasks.UpdateTask;

namespace FocusBoard.Server.Tests.Features.Tasks.UpdateTask;

public class UpdateTaskValidatorTests
{
    private readonly UpdateTaskValidator _validator = new();

    [Fact]
    public void Should_fail_for_negative_sort_order()
    {
        var request = new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Medium,
            TaskItemStatus.Todo, null, SortOrder: -1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.SortOrder);
    }

    [Fact]
    public void Should_fail_for_invalid_status()
    {
        var request = new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Medium,
            (TaskItemStatus)999, null, SortOrder: 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Should_pass_for_valid_request()
    {
        var request = new UpdateTaskRequest(
            "Задача", "Описание", TaskItemPriority.High,
            TaskItemStatus.Done, 2, SortOrder: 1,
            TagIds: new List<int> { 1, 2 });

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_pass_for_request_without_tags()
    {
        var request = new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Low,
            TaskItemStatus.Todo, null, SortOrder: 1,
            TagIds: new List<int>());

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_fail_for_duplicate_tag_ids()
    {
        var request = new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Medium,
            TaskItemStatus.Todo, null, SortOrder: 1,
            TagIds: new List<int> { 1, 1 });

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.TagIds);
    }

    [Fact]
    public void Should_fail_for_non_positive_tag_id()
    {
        var request = new UpdateTaskRequest(
            "Задача", null, TaskItemPriority.Medium,
            TaskItemStatus.Todo, null, SortOrder: 1,
            TagIds: new List<int> { 0 });

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrors();
    }
}