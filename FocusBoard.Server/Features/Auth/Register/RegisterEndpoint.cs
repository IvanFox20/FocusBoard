using FluentValidation;

namespace FocusBoard.Server.Features.Auth.Register;

public static class RegisterEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", async (
            RegisterRequest request,
            RegisterHandler handler,
            IValidator<RegisterRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var response = await handler.Handle(request, ct);
            return response is null
                ? Results.Conflict(new { error = "Email уже занят." })
                : Results.Ok(response);
        })
        .WithName("Register")
        .WithTags("Auth")
        .WithGroupName("Auth")
        .AllowAnonymous();

        return app;
    }
}