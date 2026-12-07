using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Sessions.InterruptSession;

public static class InterruptSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/interrupt", async (
            ICurrentUser currentUser,
            int id,
            InterruptSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(currentUser.UserId, id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("InterruptSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireRateLimiting("sessions")
        .RequireAuthorization();

        return app;
    }
}