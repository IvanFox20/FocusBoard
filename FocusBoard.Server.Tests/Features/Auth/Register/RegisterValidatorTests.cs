using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Auth.Register;

namespace FocusBoard.Server.Tests.Features.Auth.Register;

public class RegisterValidatorTests
{
    private readonly RegisterValidator _validator = new();

    [Theory]
    [InlineData("", "password123")]
    [InlineData("   ", "password123")]
    [InlineData("not-email", "password123")]
    public void Should_fail_for_invalid_email(string email, string password)
    {
        var result = _validator.TestValidate(new RegisterRequest(email, password));
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("test@test.com", "")]
    [InlineData("test@test.com", "short")]
    [InlineData("test@test.com", "1234567")]   // 7 символов
    public void Should_fail_for_invalid_password(string email, string password)
    {
        var result = _validator.TestValidate(new RegisterRequest(email, password));
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_pass_for_valid_request()
    {
        var result = _validator.TestValidate(
            new RegisterRequest("test@test.com", "password123"));
        result.ShouldNotHaveAnyValidationErrors();
    }
}