namespace FocusBoard.Server.Features.Auth.Register;

public record AuthResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    int UserId,
    string Email);