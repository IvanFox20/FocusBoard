using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Features.Auth.Login;

public class LoginHandler(AppDbContext db, JwtTokenService jwt)
{
    public async Task<AuthResponse?> Handle(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null) return null;

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;

        var (token, expiresAt) = jwt.Generate(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email);
    }
}