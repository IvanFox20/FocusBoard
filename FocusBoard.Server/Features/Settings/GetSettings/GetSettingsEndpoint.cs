namespace FocusBoard.Server.Features.Settings.GetSettings;

public static class GetSettingsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/settings", async (
            GetSettingsHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(ct);
            return Results.Ok(dto);
        })
        .WithName("GetSettings")
        .WithTags("Settings")
        .WithGroupName("Settings");


        return app;
    }
}