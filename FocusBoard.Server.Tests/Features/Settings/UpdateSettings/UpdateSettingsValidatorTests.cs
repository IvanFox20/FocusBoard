using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Settings.UpdateSettings;

namespace FocusBoard.Server.Tests.Features.Settings.UpdateSettings;

public class UpdateSettingsValidatorTests
{
    private readonly UpdateSettingsValidator _validator = new();

    [Theory]
    [InlineData(0, 5, 15, 4)]      // focus < 1
    [InlineData(181, 5, 15, 4)]    // focus > 180
    [InlineData(25, 0, 15, 4)]     // short < 1
    [InlineData(25, 61, 15, 4)]    // short > 60
    [InlineData(25, 5, 0, 4)]      // long < 1
    [InlineData(25, 5, 121, 4)]    // long > 120
    [InlineData(25, 5, 15, 0)]     // sessions < 1
    [InlineData(25, 5, 15, 13)]    // sessions > 12
    public void Should_fail_for_invalid_ranges(
        int focus, int shortBreak, int longBreak, int sessions)
    {
        var request = new UpdateSettingsRequest(
            focus, shortBreak, longBreak, sessions, false, false);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrors();
    }

    [Theory]
    [InlineData(1, 1, 1, 1)]
    [InlineData(25, 5, 15, 4)]
    [InlineData(180, 60, 120, 12)]
    public void Should_pass_for_valid_ranges(
        int focus, int shortBreak, int longBreak, int sessions)
    {
        var request = new UpdateSettingsRequest(
            focus, shortBreak, longBreak, sessions, true, false);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}