using FluentValidation;

namespace FocusBoard.Server.Features.Tasks.UpdateTask
{
    public static class UpdateTaskEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/tasks/{id:int}", async (
                int id,
                UpdateTaskRequest request,
                UpdateTaskHandler handler,
                IValidator<UpdateTaskRequest> validator,
                CancellationToken ct) =>
            {
                var validation = await validator.ValidateAsync(request, ct);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dto = await handler.Handle(id, request, ct);
                return dto is null ? Results.NotFound() : Results.Ok(dto);
            })
            .WithName("UpdateTask")
            .WithTags("Tasks")
            .WithGroupName("Tasks");

            return app;
        }
    }
}
