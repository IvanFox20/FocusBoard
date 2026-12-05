using FocusBoard.Server.Features.Stats.GetStats;

namespace FocusBoard.Server.Features.Stats;

public static class StatsEndpoints
{
    public static IEndpointRouteBuilder MapStatsEndpoints(this IEndpointRouteBuilder app)
    {
        GetStatsEndpoint.Map(app);
        return app;
    }
}