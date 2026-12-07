using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Projects.DeleteProject
{
    public static class DeleteProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/projects/{id:int}", async (
                ICurrentUser currentUser,
                int id,
                DeleteProjectHandler handler,
                CancellationToken ct) =>
            {
                var deleted = await handler.Handle(currentUser.UserId, id, ct);
                return deleted ? Results.NoContent() : Results.NotFound();
            })
            .WithName("DeleteProject")
            .WithTags("Projects")
            .WithGroupName("Projects")
            .RequireAuthorization();

            return app;
        }
    }
}
