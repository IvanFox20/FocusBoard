namespace FocusBoard.Server.Features.Sessions.PauseSession;

public static class PauseSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/pause", async (
            int id, PauseSessionHandler handler, CancellationToken ct) =>
        {
            var dto = await handler.Handle(id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("PauseSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions");

        return app;
    }
}