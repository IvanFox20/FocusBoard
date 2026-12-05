namespace FocusBoard.Server.Features.Sessions.InterruptSession;

public static class InterruptSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/interrupt", async (
            int id,
            InterruptSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("InterruptSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireRateLimiting("sessions");

        return app;
    }
}