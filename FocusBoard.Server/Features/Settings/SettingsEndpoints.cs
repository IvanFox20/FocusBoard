using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Features.Settings.UpdateSettings;

namespace FocusBoard.Server.Features.Settings;

public static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        GetSettingsEndpoint.Map(app);
        UpdateSettingsEndpoint.Map(app);
        return app;
    }
}