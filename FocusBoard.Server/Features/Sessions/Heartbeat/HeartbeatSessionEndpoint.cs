using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Sessions.Heartbeat;

public static class HeartbeatSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/heartbeat", async (
            ICurrentUser currentUser,
            int id,
            HeartbeatSessionHandler handler,
            CancellationToken ct) =>
        {
            var ok = await handler.Handle(currentUser.UserId, id, ct);
            return ok ? Results.NoContent() : Results.NotFound();
        })
        .WithName("HeartbeatSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireAuthorization();

        return app;
    }
}