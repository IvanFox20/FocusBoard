using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Tags.DeleteTag;

public static class DeleteTagEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/tags/{id:int}", async (
            ICurrentUser currentUser,
            int id,
            DeleteTagHandler handler,
            CancellationToken ct) =>
        {
            var deleted = await handler.Handle(currentUser.UserId, id, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteTag")
        .WithTags("Tags")
        .WithGroupName("Tags")
        .RequireAuthorization();

        return app;
    }
}