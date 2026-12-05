using FluentValidation;

namespace FocusBoard.Server.Features.Projects.UpdateProject
{
    public static class UpdateProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/projects/{id:int}", async (
                int id,
                UpdateProjectRequest request,
                UpdateProjectHandler handler,
                IValidator<UpdateProjectRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(id, request, ct);
                return dto is null ? Results.NotFound() : Results.Ok(dto);
            })
            .WithName("UpdateProject")
            .WithTags("Projects")
            .WithGroupName("Projects");

            return app;
        }
    }
}
