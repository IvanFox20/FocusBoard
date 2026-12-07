using FluentValidation;
using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Tags.CreateTag;

public static class CreateTagEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tags", async (
            ICurrentUser currentUser,
            CreateTagRequest request,
            CreateTagHandler handler,
            IValidator<CreateTagRequest> validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var dto = await handler.Handle(currentUser.UserId, request, ct);
            return dto is null
                ? Results.BadRequest(new
                {
                    error = "Проект не найден или тег с таким именем уже существует."
                })
                : Results.Created($"/api/tags/{dto.Id}", dto);
        })
        .WithName("CreateTag")
        .WithTags("Tags")
        .WithGroupName("Tags")
        .RequireAuthorization();

        return app;
    }
}