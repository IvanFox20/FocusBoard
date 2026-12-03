using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Features.Sessions.InterruptSession;
using FocusBoard.Server.Features.Sessions.StartSession;

namespace FocusBoard.Server.Features.Sessions;

public static class SessionsEndpoints
{
    public static IEndpointRouteBuilder MapSessionsEndpoints(this IEndpointRouteBuilder app)
    {
        StartSessionEndpoint.Map(app);
        CompleteSessionEndpoint.Map(app);
        InterruptSessionEndpoint.Map(app);
        GetActiveSessionEndpoint.Map(app);
        return app;
    }
}