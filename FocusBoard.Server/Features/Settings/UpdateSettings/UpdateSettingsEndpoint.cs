using FluentValidation;
using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Settings.UpdateSettings;

public static class UpdateSettingsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/settings", async (
            ICurrentUser currentUser,
            UpdateSettingsRequest request,
            UpdateSettingsHandler handler,
            IValidator<UpdateSettingsRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var dto = await handler.Handle(currentUser.UserId, request, ct);
            return Results.Ok(dto);
        })
        .WithName("UpdateSettings")
        .WithTags("Settings")
        .WithGroupName("Settings")
        .RequireAuthorization();

        return app;
    }
}