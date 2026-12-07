using FocusBoard.Server.Common;

namespace FocusBoard.Server.Features.Tags.GetTags;

public static class GetTagsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tags", async (
            ICurrentUser currentUser,
            int? projectId,
            bool? all,
            GetTagsHandler handler,
            CancellationToken ct) =>
        {
            var tags = await handler.Handle(currentUser.UserId, projectId, all ?? false, ct);
            return Results.Ok(tags);
        })
        .WithName("GetTags")
        .WithTags("Tags")
        .WithGroupName("Tags")
        .RequireAuthorization();

        return app;
    }
}