using FluentValidation;
using FocusBoard.Server.Data;
using FocusBoard.Server.Features.Projects;
using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Features.Projects.GetProjects;
using FocusBoard.Server.Features.Projects.UpdateProject;
using FocusBoard.Server.Features.Sessions;
using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Features.Sessions.Heartbeat;
using FocusBoard.Server.Features.Sessions.InterruptSession;
using FocusBoard.Server.Features.Sessions.PauseSession;
using FocusBoard.Server.Features.Sessions.ResumeSession;
using FocusBoard.Server.Features.Sessions.SkipSession;
using FocusBoard.Server.Features.Sessions.StartSession;
using FocusBoard.Server.Features.Settings;
using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Features.Settings.UpdateSettings;
using FocusBoard.Server.Features.Stats;
using FocusBoard.Server.Features.Stats.GetStats;
using FocusBoard.Server.Features.Tags;
using FocusBoard.Server.Features.Tags.CreateTag;
using FocusBoard.Server.Features.Tags.DeleteTag;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Features.Tags.UpdateTag;
using FocusBoard.Server.Features.Tasks;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Features.Tasks.DeleteTask;
using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Features.Tasks.UpdateTask;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. Инфраструктура: БД
// ============================================================

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DataBase"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null)));

// ============================================================
// 2. Инфраструктура: кэш
//    L1 — in-memory (автоматически)
//    L2 — Redis через IDistributedCache
// ============================================================

// 2.1. Redis как IDistributedCache (L2)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "FocusBoard:";   // префикс для всех ключей в Redis
});

// 2.2. HybridCache — использует IDistributedCache как L2 автоматически
builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),           // TTL в L2 (Redis)
        LocalCacheExpiration = TimeSpan.FromMinutes(1) // TTL в L1 (in-memory)
    };
});

// ============================================================
// 3. Валидаторы (сканирование сборки)
// ============================================================

builder.Services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);

// ============================================================
// 4. Хендлеры — явная регистрация по слайсам
// ============================================================

// Sessions
builder.Services.AddScoped<HeartbeatSessionHandler>();
builder.Services.AddScoped<StartSessionHandler>();
builder.Services.AddScoped<CompleteSessionHandler>();
builder.Services.AddScoped<InterruptSessionHandler>();
builder.Services.AddScoped<GetActiveSessionHandler>();
builder.Services.AddScoped<PauseSessionHandler>();
builder.Services.AddScoped<ResumeSessionHandler>();
builder.Services.AddScoped<SkipSessionHandler>();

// Settings
builder.Services.AddScoped<GetSettingsHandler>();
builder.Services.AddScoped<UpdateSettingsHandler>();

// Projects
builder.Services.AddScoped<CreateProjectHandler>();
builder.Services.AddScoped<GetProjectsHandler>();
builder.Services.AddScoped<UpdateProjectHandler>();
builder.Services.AddScoped<DeleteProjectHandler>();

// Tasks
builder.Services.AddScoped<CreateTaskHandler>();
builder.Services.AddScoped<GetTasksHandler>();
builder.Services.AddScoped<UpdateTaskHandler>();
builder.Services.AddScoped<DeleteTaskHandler>();

// Tags
builder.Services.AddScoped<GetTagsHandler>();
builder.Services.AddScoped<CreateTagHandler>();
builder.Services.AddScoped<UpdateTagHandler>();
builder.Services.AddScoped<DeleteTagHandler>();

// Stats
builder.Services.AddScoped<GetStatsHandler>();

// ============================================================
// 5. Swagger / OpenAPI
// ============================================================

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FocusBoard API",
        Version = "v1",
        Description = "REST API для Focus Board — To-Do менеджер с Pomodoro таймером.",
        Contact = new OpenApiContact { Name = "FocusBoard", Url = new Uri("https://github.com/") }
    });

    // Группировка эндпоинтов по тегам (WithTags) в UI
    options.TagActionsBy(api => api.GroupName is not null
        ? new[] { api.GroupName }
        : new[] { api.ActionDescriptor.RouteValues["controller"] ?? "Default" });

    options.DocInclusionPredicate((_, _) => true);

    // Поддержка enum как строк в примерах (TaskStatus: Todo, InProgress, Done)
    options.UseInlineDefinitionsForEnums();

    // Комментарии из XML (см. шаг ниже — включить генерацию в .csproj)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

// ============================================================
// 6. CORS — для Vue-клиента в dev
// ============================================================

const string DevCorsPolicy = "DevCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",   // Vite default
                "https://localhost:5173",
                "http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ============================================================
// 7. Опционально: ProblemDetails для единообразных ошибок
// ============================================================

builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("sessions", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 30;     // 30 запросов в минуту на IP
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

var app = builder.Build();
app.UseRateLimiter();

// Временный блок для разработки: применяет неприменённые миграции при старте
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// ============================================================
// 8. Pipeline
// ============================================================

if (app.Environment.IsDevelopment())
{
    // Swagger UI: https://localhost:{port}/swagger
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "FocusBoard API v1");
        options.RoutePrefix = "swagger";        // UI на /swagger
        options.DocumentTitle = "FocusBoard API";
        options.DisplayRequestDuration();        // показывает время выполнения запроса
        options.EnableDeepLinking();             // прямые ссылки на операции
        options.EnableFilter();                  // поиск по эндпоинтам
        options.DefaultModelsExpandDepth(1);     // свернуть схемы по умолчанию
    });

    // Редирект с корня на Swagger в dev — удобно при отладке
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseExceptionHandler();       // ProblemDetails из коробки
//app.UseHttpsRedirection();
app.UseCors(DevCorsPolicy);

// ============================================================
// 9. Эндпоинты по фичам
// ============================================================

app.MapProjectsEndpoints();
app.MapTasksEndpoints();
app.MapSettingsEndpoints();
app.MapSessionsEndpoints();
app.MapTagsEndpoints();
app.MapStatsEndpoints();

app.Run();