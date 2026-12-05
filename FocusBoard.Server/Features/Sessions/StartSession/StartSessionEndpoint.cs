using FluentValidation;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public static class StartSessionEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions/start", async (
            StartSessionRequest request,
            StartSessionHandler handler,
            IValidator<StartSessionRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var dto = await handler.Handle(request, ct);
            if (dto is null)
            {
                return Results.Conflict(new
                {
                    error = "Уже есть активная сессия или задача не найдена."
                });
            }

            return Results.Created($"/api/sessions/{dto.Id}", dto);
        })
        .WithName("StartSession")
        .WithTags("Sessions")
        .WithGroupName("Sessions")
        .RequireRateLimiting("sessions");

        return app;
    }
}