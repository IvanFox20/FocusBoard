namespace FocusBoard.Server.Features.Sessions.SkipSession;

public static class SkipSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/skip", async (
            int id,
            SkipSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("SkipSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireRateLimiting("sessions");

        return app;
    }
}