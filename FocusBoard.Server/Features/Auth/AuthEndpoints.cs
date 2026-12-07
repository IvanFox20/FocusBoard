using FocusBoard.Server.Features.Auth.Login;
using FocusBoard.Server.Features.Auth.Register;

namespace FocusBoard.Server.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        RegisterEndpoint.Map(app);
        LoginEndpoint.Map(app);
        return app;
    }
}