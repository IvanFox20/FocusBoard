using FluentValidation;

namespace FocusBoard.Server.Features.Tags.UpdateTag;

public static class UpdateTagEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/tags/{id:int}", async (
            int id,
            UpdateTagRequest request,
            UpdateTagHandler handler,
            IValidator<UpdateTagRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var dto = await handler.Handle(id, request, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("UpdateTag")
        .WithTags("Tags")
        .WithGroupName("Tags");

        return app;
    }
}