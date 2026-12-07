using FocusBoard.Server.Common;
using FocusBoard.Server.Features.Sessions.PauseSession;

namespace FocusBoard.Server.Features.Sessions.ResumeSession
{
    public class ResumeSessionEndpoint
    {
        public static IEndpointRouteBuilder Map(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/sessions/{id:int}/resume", async (
                ICurrentUser currentUser,
                int id, ResumeSessionHandler handler, CancellationToken ct) =>
            {
                var dto = await handler.Handle(currentUser.UserId, id, ct);
                return dto is null ? Results.NotFound() : Results.Ok(dto);
            })
            .WithName("ResumeSession")
            .WithTags("Sessions")
            .WithGroupName("Sessions")
            .RequireAuthorization();

            return app;
        }
    }
}
