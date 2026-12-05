namespace FocusBoard.Server.Features.Tasks.DeleteTask
{
    public static class DeleteTaskEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/tasks/{id:int}", async (
                int id,
                DeleteTaskHandler handler,
                CancellationToken ct) =>
            {
                var deleted = await handler.Handle(id, ct);
                return deleted ? Results.NoContent() : Results.NotFound();
            })
            .WithName("DeleteTask")
            .WithTags("Tasks")
            .WithGroupName("Tasks");

            return app;
        }
    }
}
