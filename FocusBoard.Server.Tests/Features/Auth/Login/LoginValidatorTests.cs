using FluentValidation.TestHelper;
using FocusBoard.Server.Features.Auth.Login;

namespace FocusBoard.Server.Tests.Features.Auth.Login;

public class LoginValidatorTests
{
    private readonly LoginValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-email")]
    public void Should_fail_for_invalid_email(string email)
    {
        var result = _validator.TestValidate(new LoginRequest(email, "password"));
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_fail_for_empty_password()
    {
        var result = _validator.TestValidate(new LoginRequest("test@test.com", ""));
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_pass_for_valid_request()
    {
        var result = _validator.TestValidate(
            new LoginRequest("test@test.com", "password123"));
        result.ShouldNotHaveAnyValidationErrors();
    }
}