using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Auth.Login;
using FocusBoard.Server.Features.Auth.Register;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.Extensions.Options;

namespace FocusBoard.Server.Tests.Features.Auth.Login;

public class LoginHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly LoginHandler _handler;
    private readonly RegisterHandler _register;

    public LoginHandlerTests()
    {
        _testDb = new TestDatabase();

        var options = Options.Create(new JwtOptions
        {
            Secret = "test-secret-minimum-32-chars-xxxxxxxxx",
            Issuer = "FocusBoard",
            Audience = "FocusBoard",
            ExpirationMinutes = 60
        });
        var jwt = new JwtTokenService(options);

        _handler = new LoginHandler(_testDb.Db, jwt);
        _register = new RegisterHandler(_testDb.Db, jwt);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_token_for_valid_credentials()
    {
        await _register.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        var response = await _handler.Handle(
            new LoginRequest("test@test.com", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("test@test.com", response.Email);
        Assert.NotEmpty(response.Token);
    }

    [Fact]
    public async Task Handle_works_with_uppercase_email()
    {
        await _register.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        var response = await _handler.Handle(
            new LoginRequest("TEST@TEST.COM", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
    }

    [Fact]
    public async Task Handle_returns_null_for_wrong_password()
    {
        await _register.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        var response = await _handler.Handle(
            new LoginRequest("test@test.com", "wrong-password"),
            CancellationToken.None);

        Assert.Null(response);
    }

    [Fact]
    public async Task Handle_returns_null_for_unknown_email()
    {
        var response = await _handler.Handle(
            new LoginRequest("nobody@test.com", "password123"),
            CancellationToken.None);

        Assert.Null(response);
    }
}