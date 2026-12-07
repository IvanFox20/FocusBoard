using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Settings.GetSettings;

public static class GetSettingsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/settings", async (
            ICurrentUser currentUser,
            GetSettingsHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(currentUser.UserId, ct);
            return Results.Ok(dto);
        })
        .WithName("GetSettings")
        .WithTags("Settings")
        .WithGroupName("Settings")
        .RequireAuthorization();


        return app;
    }
}