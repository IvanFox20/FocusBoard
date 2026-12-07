using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Projects.GetProjects
{
    public static class GetProjectsEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/projects", async (
                ICurrentUser currentUser,
                GetProjectsHandler handler,
                CancellationToken ct) =>
            {
                var projects = await handler.Handle(currentUser.UserId, ct);
                return Results.Ok(projects);
            })
            .WithName("GetProjects")
            .WithTags("Projects")
            .WithGroupName("Projects")
            .RequireAuthorization();

            return app;
        }
    }
}
