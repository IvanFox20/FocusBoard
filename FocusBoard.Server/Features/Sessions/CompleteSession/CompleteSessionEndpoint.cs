namespace FocusBoard.Server.Features.Sessions.CompleteSession;

public static class CompleteSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/{id:int}/complete", async (
            int id,
            CompleteSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("CompleteSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions");

        return app;
    }
}