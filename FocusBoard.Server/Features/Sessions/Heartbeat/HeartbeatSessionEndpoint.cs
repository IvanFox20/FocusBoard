namespace FocusBoard.Server.Features.Sessions.Heartbeat;

public static class HeartbeatSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/heartbeat", async (
            int id,
            HeartbeatSessionHandler handler,
            CancellationToken ct) =>
        {
            var ok = await handler.Handle(id, ct);
            return ok ? Results.NoContent() : Results.NotFound();
        })
        .WithName("HeartbeatSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions");

        return app;
    }
}