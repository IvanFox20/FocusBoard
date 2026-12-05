namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public static class GetActiveSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/sessions/active", async (
            GetActiveSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(ct);
            return dto is null ? Results.NoContent() : Results.Ok(dto);
        })
        .WithName("GetActiveSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions");

        return app;
    }
}