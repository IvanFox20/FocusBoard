using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Tasks.GetTasks
{
    public static class GetTasksEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/tasks", async (
                int? projectId,
                TaskItemStatus? status,
                GetTasksHandler handler,
                CancellationToken ct) =>
            {
                var request = new GetTasksRequest(projectId, status);
                var tasks = await handler.Handle(request, ct);
                return Results.Ok(tasks);
            })
            .WithName("GetTasks")
            .WithTags("Tasks")
            .WithGroupName("Tasks");
            
            return app;
        }
    }
}
