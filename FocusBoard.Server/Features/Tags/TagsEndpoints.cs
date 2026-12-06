using FocusBoard.Server.Features.Tags.CreateTag;
using FocusBoard.Server.Features.Tags.DeleteTag;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Features.Tags.UpdateTag;

namespace FocusBoard.Server.Features.Tags;

public static class TagsEndpoints
{
    public static IEndpointRouteBuilder MapTagsEndpoints(this IEndpointRouteBuilder app)
    {
        GetTagsEndpoint.Map(app);
        CreateTagEndpoint.Map(app);
        UpdateTagEndpoint.Map(app);
        DeleteTagEndpoint.Map(app);
        return app;
    }
}