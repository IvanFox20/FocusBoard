namespace FocusBoard.Server.Features.Tags.GetTags;

public static class GetTagsEndpoint
{
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tags", async (
            int? projectId,
            bool? all,
            GetTagsHandler handler,
            CancellationToken ct) =>
        {
            var tags = await handler.Handle(projectId, all ?? false, ct);
            return Results.Ok(tags);
        })
        .WithName("GetTags")
        .WithTags("Tags")
        .WithGroupName("Tags");

        return app;
    }
}