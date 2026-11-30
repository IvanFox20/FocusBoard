using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Features.Projects.GetProjects;
using FocusBoard.Server.Features.Projects.UpdateProject;

namespace FocusBoard.Server.Features.Projects
{
    public static class ProjectsEndpoints
    {
        public static IEndpointRouteBuilder MapProjectsEndpoints(this IEndpointRouteBuilder app)
        {
            CreateProjectEndpoint.Map(app);
            GetProjectsEndpoint.Map(app);
            UpdateProjectEndpoint.Map(app);
            DeleteProjectEndpoint.Map(app);
            return app;
        }
    }
}
