using FocusBoard.Server.Data;
using FocusBoard.Server.Extensions;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── 1. Инфраструктура: БД, кэш, JWT-сервисы ────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ── 2. Аутентификация и авторизация (JWT) ──────────────────
builder.Services.AddJwtAuthentication(builder.Configuration);

// ── 3. API-обвязка: Swagger, CORS, ProblemDetails, RateLimiter
builder.Services.AddApiServices(builder.Environment);

// ── 4. Мои сервисы: валидаторы + хендлеры ──────────────────
builder.Services.AddFeatures();

var app = builder.Build();

// ── 5. Миграции ────────────────────────────────────────────
// В dev — всегда. В контейнере (Production) включаются переменной
// Database__MigrateOnStart=true, чтобы `docker compose up` поднимал
// готовую БД без ручного `dotnet ef database update`.
var migrateOnStart = app.Environment.IsDevelopment()
    || app.Configuration.GetValue<bool>("Database:MigrateOnStart");

if (migrateOnStart)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// ── 6. Middleware + эндпоинты ──────────────────────────────
app.UseAppPipeline(app.Environment);

app.Run();