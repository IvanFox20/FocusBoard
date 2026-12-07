using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Tasks.DeleteTask
{
    public static class DeleteTaskEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/tasks/{id:int}", async (
                ICurrentUser currentUser,
                int id,
                DeleteTaskHandler handler,
                CancellationToken ct) =>
            {
                var deleted = await handler.Handle(currentUser.UserId, id, ct);
                return deleted ? Results.NoContent() : Results.NotFound();
            })
            .WithName("DeleteTask")
            .WithTags("Tasks")
            .WithGroupName("Tasks")
            .RequireAuthorization();

            return app;
        }
    }
}
