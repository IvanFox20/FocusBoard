namespace FocusBoard.Server.Features.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
           .AllowAnonymous()
           .ExcludeFromDescription()
           .WithName("Health")
           .WithTags("Health");

        return app;
    }
}