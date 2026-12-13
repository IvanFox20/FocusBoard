using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Auth.Register;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FocusBoard.Server.Tests.Features.Auth.Register;

public class RegisterHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly RegisterHandler _handler;

    public RegisterHandlerTests()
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
        _handler = new RegisterHandler(_testDb.Db, jwt);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_creates_user_with_hashed_password()
    {
        var response = await _handler.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("test@test.com", response.Email);
        Assert.True(response.UserId > 0);
        Assert.NotEmpty(response.Token);

        var user = await _testDb.Db.Users.SingleAsync();
        Assert.Equal("test@test.com", user.Email);
        Assert.NotEqual("password123", user.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("password123", user.PasswordHash));
    }

    [Fact]
    public async Task Handle_creates_default_settings()
    {
        var response = await _handler.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);

        var settings = await _testDb.Db.UserSettings
            .FirstOrDefaultAsync(s => s.UserId == response.UserId);
        Assert.NotNull(settings);
        Assert.Equal(25, settings.FocusDurationMinutes);
        Assert.Equal(5, settings.ShortBreakMinutes);
        Assert.Equal(15, settings.LongBreakMinutes);
        Assert.Equal(4, settings.SessionsBeforeLongBreak);
        Assert.True(settings.ShowCat);
        Assert.Equal(60, settings.BellVolume);
    }

    [Fact]
    public async Task Handle_normalizes_email_to_lowercase()
    {
        var response = await _handler.Handle(
            new RegisterRequest("TEST@TEST.COM", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("test@test.com", response.Email);

        var user = await _testDb.Db.Users.SingleAsync();
        Assert.Equal("test@test.com", user.Email);
    }

    [Fact]
    public async Task Handle_trims_email()
    {
        var response = await _handler.Handle(
            new RegisterRequest("  test@test.com  ", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("test@test.com", response.Email);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_email()
    {
        await _handler.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        var second = await _handler.Handle(
            new RegisterRequest("test@test.com", "another456"),
            CancellationToken.None);

        Assert.Null(second);
    }

    [Fact]
    public async Task Handle_returns_null_for_duplicate_email_case_insensitive()
    {
        await _handler.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        var second = await _handler.Handle(
            new RegisterRequest("TEST@TEST.COM", "another456"),
            CancellationToken.None);

        Assert.Null(second);
    }

    [Fact]
    public async Task Handle_generates_valid_jwt_token()
    {
        var response = await _handler.Handle(
            new RegisterRequest("test@test.com", "password123"),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.NotEmpty(response.Token);

        // JWT состоит из трёх частей: header.payload.signature
        var parts = response.Token.Split('.');
        Assert.Equal(3, parts.Length);

        Assert.True(response.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.True(response.ExpiresAt < DateTimeOffset.UtcNow.AddHours(2));
    }
}