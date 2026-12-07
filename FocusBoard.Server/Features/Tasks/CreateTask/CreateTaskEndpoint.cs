using FluentValidation;
using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Tasks.CreateTask
{
    public static class CreateTaskEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/tasks", async (
                ICurrentUser currentUser,
                CreateTaskRequest request,
                CreateTaskHandler handler,
                IValidator<CreateTaskRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(currentUser.UserId, request, ct);
                return dto is null
                    ? Results.BadRequest(new { error = "Проект не найден." })
                    : Results.Created($"/api/tasks/{dto.Id}", dto);
            })
            .WithName("CreateTask")
            .WithTags("Tasks")
            .WithGroupName("Tasks")
            .RequireAuthorization();

            return app;
        }
    }
}
