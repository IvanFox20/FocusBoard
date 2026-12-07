using FocusBoard.Server.Features.Auth;
using FocusBoard.Server.Features.Health;
using FocusBoard.Server.Features.Projects;
using FocusBoard.Server.Features.Sessions;
using FocusBoard.Server.Features.Settings;
using FocusBoard.Server.Features.Stats;
using FocusBoard.Server.Features.Tags;
using FocusBoard.Server.Features.Tasks;

namespace FocusBoard.Server.Extensions;

public static class PipelineExtensions
{
    public static WebApplication UseAppPipeline(
        this WebApplication app,
        IWebHostEnvironment environment)
    {
        // ── Swagger (только в dev) ─────────────────────────────
        if (environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "FocusBoard API v1");
                options.RoutePrefix = "swagger";
                options.DocumentTitle = "FocusBoard API";
                options.DisplayRequestDuration();
                options.EnableDeepLinking();
                options.EnableFilter();
                options.DefaultModelsExpandDepth(1);
            });

            app.MapGet("/", () => Results.Redirect("/swagger"))
               .ExcludeFromDescription();
        }

        // ── Общие middleware ──────────────────────────────────
        app.UseExceptionHandler();
        // app.UseHttpsRedirection();   // отключено: нет HTTPS-профиля локально

        app.UseCors(ApiExtensions.DevCorsPolicy);

        // ── Rate limiter ──────────────────────────────────────
        app.UseRateLimiter();

        // ── Авторизация — порядок важен! ──────────────────────
        app.UseAuthentication();
        app.UseAuthorization();

        // ── Эндпоинты ─────────────────────────────────────────
        app.MapHealthEndpoints();
        app.MapAuthEndpoints();
        app.MapProjectsEndpoints();
        app.MapTasksEndpoints();
        app.MapTagsEndpoints();
        app.MapSessionsEndpoints();
        app.MapSettingsEndpoints();
        app.MapStatsEndpoints();

        return app;
    }
}