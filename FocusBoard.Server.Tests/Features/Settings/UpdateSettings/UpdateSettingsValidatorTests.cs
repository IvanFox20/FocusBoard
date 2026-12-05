using FluentValidation.TestHelper;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Settings.UpdateSettings;

namespace FocusBoard.Server.Tests.Features.Settings.UpdateSettings;

public class UpdateSettingsValidatorTests
{
    private readonly UpdateSettingsValidator _validator = new();

    [Theory]
    [InlineData(0, 5, 15, 4)]
    [InlineData(181, 5, 15, 4)]
    [InlineData(25, 0, 15, 4)]
    [InlineData(25, 61, 15, 4)]
    [InlineData(25, 5, 0, 4)]
    [InlineData(25, 5, 121, 4)]
    [InlineData(25, 5, 15, 0)]
    [InlineData(25, 5, 15, 13)]
    public void Should_fail_for_invalid_ranges(
        int focus, int shortBreak, int longBreak, int sessions)
    {
        var request = new UpdateSettingsRequest(
            focus, shortBreak, longBreak, sessions,
            AutoStartBreak: false, AutoStartNextFocus: false,
            WeekStartDay: WeekStartDay.Monday, ShowCat: true);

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
            focus, shortBreak, longBreak, sessions,
            AutoStartBreak: true, AutoStartNextFocus: false,
            WeekStartDay: WeekStartDay.Monday, ShowCat: true);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    // ============================================================
    // WeekStartDay
    // ============================================================

    [Fact]
    public void Should_fail_for_invalid_week_start_day()
    {
        var request = new UpdateSettingsRequest(
            25, 5, 15, 4, false, false, (WeekStartDay)999, ShowCat: true);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.WeekStartDay);
    }

    [Theory]
    [InlineData(WeekStartDay.Monday)]
    [InlineData(WeekStartDay.Saturday)]
    [InlineData(WeekStartDay.Sunday)]
    public void Should_pass_for_all_valid_week_start_days(WeekStartDay day)
    {
        var request = new UpdateSettingsRequest(
            25, 5, 15, 4, false, false, day, ShowCat: true);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}