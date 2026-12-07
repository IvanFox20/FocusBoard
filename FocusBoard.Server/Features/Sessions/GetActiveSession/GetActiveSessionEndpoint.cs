using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Sessions.GetActiveSession;

public static class GetActiveSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/sessions/active", async (
            ICurrentUser currentUser,
            GetActiveSessionHandler handler,
            CancellationToken ct) =>
        {
            var dto = await handler.Handle(currentUser.UserId, ct);
            return dto is null ? Results.NoContent() : Results.Ok(dto);
        })
        .WithName("GetActiveSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireAuthorization();

        return app;
    }
}