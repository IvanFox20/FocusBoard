namespace FocusBoard.Server.Features.Projects.GetProjects
{
    public static class GetProjectsEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/projects", async (
                GetProjectsHandler handler,
                CancellationToken ct) =>
            {
                var projects = await handler.Handle(ct);
                return Results.Ok(projects);
            })
            .WithName("GetProjects")
            .WithTags("Projects")
            .WithGroupName("Projects");

            return app;
        }
    }
}
