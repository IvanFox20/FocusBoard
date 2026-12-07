using FluentValidation;
using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Projects.CreateProject
{
    public static class CreateProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/projects", async (
                ICurrentUser currentUser,
                CreateProjectRequest request,
                CreateProjectHandler handler,
                IValidator<CreateProjectRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(currentUser.UserId, request, ct);
                return Results.Created($"/api/projects/{dto.Id}", dto);
            })
            .WithName("CreateProject")
            .WithTags("Projects")
            .WithGroupName("Projects")
            .RequireAuthorization();
            return app;
        }
    }
}
