using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FocusBoard.Server.Common;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int UserId
    {
        get
        {
            var value = accessor.HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(value, out var id)) return id;
            throw new UnauthorizedAccessException("User not authenticated.");
        }
    }

    public bool IsAuthenticated =>
        accessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;
}