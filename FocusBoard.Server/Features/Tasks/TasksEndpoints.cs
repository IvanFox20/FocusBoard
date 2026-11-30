using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Features.Tasks.DeleteTask;
using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Features.Tasks.UpdateTask;

namespace FocusBoard.Server.Features.Tasks
{
    public static class TasksEndpoints
    {
        public static IEndpointRouteBuilder MapTasksEndpoints(this IEndpointRouteBuilder app)
        {
            CreateTaskEndpoint.Map(app);
            GetTasksEndpoint.Map(app);
            UpdateTaskEndpoint.Map(app);
            DeleteTaskEndpoint.Map(app);
            return app;
        }
    }
}
