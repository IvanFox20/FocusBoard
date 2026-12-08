using FocusBoard.Server.Data;
using FocusBoard.Server.Extensions;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddApiServices(builder.Environment);

builder.Services.AddFeatures();

var app = builder.Build();

// В dev — всегда, в контейнере — по Database__MigrateOnStart=true.
var migrateOnStart = app.Environment.IsDevelopment()
    || app.Configuration.GetValue<bool>("Database:MigrateOnStart");

if (migrateOnStart)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseAppPipeline(app.Environment);

app.Run();