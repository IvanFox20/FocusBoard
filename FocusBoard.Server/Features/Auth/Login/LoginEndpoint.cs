using FluentValidation;

namespace FocusBoard.Server.Features.Auth.Login;

public static class LoginEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            LoginHandler handler,
            IValidator<LoginRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var response = await handler.Handle(request, ct);
            return response is null
                ? Results.Unauthorized()
                : Results.Ok(response);
        })
        .WithName("Login")
        .WithTags("Auth")
        .WithGroupName("Auth")
        .AllowAnonymous();

        return app;
    }
}