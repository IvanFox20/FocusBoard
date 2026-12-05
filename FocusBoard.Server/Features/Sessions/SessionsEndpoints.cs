using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Features.Sessions.InterruptSession;
using FocusBoard.Server.Features.Sessions.PauseSession;
using FocusBoard.Server.Features.Sessions.ResumeSession;
using FocusBoard.Server.Features.Sessions.StartSession;
using FocusBoard.Server.Features.Sessions.SkipSession;

namespace FocusBoard.Server.Features.Sessions;

public static class SessionsEndpoints
{
    public static IEndpointRouteBuilder MapSessionsEndpoints(this IEndpointRouteBuilder app)
    {
        StartSessionEndpoint.Map(app);
        CompleteSessionEndpoint.Map(app);
        InterruptSessionEndpoint.Map(app);
        GetActiveSessionEndpoint.Map(app);
        PauseSessionEndpoint.Map(app);
        ResumeSessionEndpoint.Map(app);
        SkipSessionEndpoint.Map(app);
        return app;
    }
}