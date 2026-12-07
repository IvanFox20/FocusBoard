using FluentValidation;
using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Projects.UpdateProject
{
    public static class UpdateProjectEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/projects/{id:int}", async (
                ICurrentUser currentUser,
                int id,
                UpdateProjectRequest request,
                UpdateProjectHandler handler,
                IValidator<UpdateProjectRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(currentUser.UserId, id, request, ct);
                return dto is null ? Results.NotFound() : Results.Ok(dto);
            })
            .WithName("UpdateProject")
            .WithTags("Projects")
            .WithGroupName("Projects")
            .RequireAuthorization();

            return app;
        }
    }
}
