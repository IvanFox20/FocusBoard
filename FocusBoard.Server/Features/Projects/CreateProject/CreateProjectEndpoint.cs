using FluentValidation;

namespace FocusBoard.Server.Features.Projects.CreateProject
{
    public static class CreateProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/projects", async (
                CreateProjectRequest request,
                CreateProjectHandler handler,
                IValidator<CreateProjectRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(request, ct);
                return Results.Created($"/api/projects/{dto.Id}", dto);
            })
            .WithName("CreateProject")
            .WithTags("Projects")
            .WithGroupName("Projects");

            return app;
        }
    }
}
