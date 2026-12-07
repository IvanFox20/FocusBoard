using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Stats.GetStats;

public static class GetStatsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/stats", async (
            ICurrentUser currentUser,
            string? period,
            int? tz,
            GetStatsHandler handler,
            CancellationToken ct) =>
        {
            var request = new GetStatsRequest(period ?? "week", tz ?? 0);
            var response = await handler.Handle(currentUser.UserId, request, ct);
            return Results.Ok(response);
        })
        .WithName("GetStats")
        .WithTags("Stats")
        .WithGroupName("Stats")
        .RequireAuthorization();

        return app;
    }
}