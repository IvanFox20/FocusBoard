namespace FocusBoard.Server.Features.Projects.DeleteProject
{
    public static class DeleteProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/projects/{id:int}", async (
                int id,
                DeleteProjectHandler handler,
                CancellationToken ct) =>
            {
                var deleted = await handler.Handle(id, ct);
                return deleted ? Results.NoContent() : Results.NotFound();
            })
            .WithName("DeleteProject")
            .WithTags("Projects")
            .WithGroupName("Projects");

            return app;
        }
    }
}
