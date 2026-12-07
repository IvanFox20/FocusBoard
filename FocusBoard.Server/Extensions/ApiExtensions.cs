using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

namespace FocusBoard.Server.Extensions;

public static class ApiExtensions
{
    public const string DevCorsPolicy = "DevCors";

    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        // ── Swagger ────────────────────────────────────────────
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FocusBoard API",
                Version = "v1",
                Description = "REST API для Focus Board — To-Do менеджер с Pomodoro таймером.",
                Contact = new OpenApiContact
                {
                    Name = "FocusBoard",
                    Url = new Uri("https://github.com/")
                }
            });

            options.TagActionsBy(api => api.GroupName is not null
                ? new[] { api.GroupName }
                : new[] { api.ActionDescriptor.RouteValues["controller"] ?? "Default" });

            options.DocInclusionPredicate((_, _) => true);
            options.UseInlineDefinitionsForEnums();

            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            // ── JWT в Swagger UI ──────────────────────────────
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Введите JWT-токен (без префикса 'Bearer ')."
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
            });
        });

        // ── CORS ──────────────────────────────────────────────
        services.AddCors(options =>
        {
            options.AddPolicy(DevCorsPolicy, policy =>
            {
                policy
                    .WithOrigins(
                        "http://localhost:5173",
                        "https://localhost:5173",
                        "http://localhost:3000")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        // ── ProblemDetails ────────────────────────────────────
        services.AddProblemDetails();

        // ── JSON: enum как строки ─────────────────────────────
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        // ── RateLimiter ───────────────────────────────────────
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("sessions", opt =>
            {
                opt.Window = TimeSpan.FromMinutes(1);
                opt.PermitLimit = 30;
                opt.QueueLimit = 0;
            });

            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = "Слишком много запросов. Подождите минуту."
                }, ct);
            };
        });

        return services;
    }
}