using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Features.Auth.Register;

public class RegisterHandler(AppDbContext db, JwtTokenService jwt)
{
    public async Task<AuthResponse?> Handle(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return null;

        var user = new User
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        // Дефолтные настройки
        db.UserSettings.Add(new UserSettings { UserId = user.Id });
        await db.SaveChangesAsync(ct);

        var (token, expiresAt) = jwt.Generate(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email);
    }
}