namespace FocusBoard.Server.Features.Stats.GetStats;

public static class GetStatsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/stats", async (
            string? period,
            int? tz,
            GetStatsHandler handler,
            CancellationToken ct) =>
        {
            var request = new GetStatsRequest(period ?? "week", tz ?? 0);
            var response = await handler.Handle(request, ct);
            return Results.Ok(response);
        })
        .WithName("GetStats")
        .WithTags("Stats")
        .WithGroupName("Stats");

        return app;
    }
}