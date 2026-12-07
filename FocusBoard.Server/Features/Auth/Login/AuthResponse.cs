namespace FocusBoard.Server.Features.Auth.Login;

public record AuthResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    int UserId,
    string Email);