using FluentValidation;
using FocusBoard.Server.Features.Auth.Login;
using FocusBoard.Server.Features.Auth.Register;
using FocusBoard.Server.Features.Projects.CreateProject;
using FocusBoard.Server.Features.Projects.DeleteProject;
using FocusBoard.Server.Features.Projects.GetProjects;
using FocusBoard.Server.Features.Projects.UpdateProject;
using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Features.Sessions.Heartbeat;
using FocusBoard.Server.Features.Sessions.InterruptSession;
using FocusBoard.Server.Features.Sessions.PauseSession;
using FocusBoard.Server.Features.Sessions.ResumeSession;
using FocusBoard.Server.Features.Sessions.SkipSession;
using FocusBoard.Server.Features.Sessions.StartSession;
using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Features.Settings.UpdateSettings;
using FocusBoard.Server.Features.Stats.GetStats;
using FocusBoard.Server.Features.Tags.CreateTag;
using FocusBoard.Server.Features.Tags.DeleteTag;
using FocusBoard.Server.Features.Tags.GetTags;
using FocusBoard.Server.Features.Tags.UpdateTag;
using FocusBoard.Server.Features.Tasks.CreateTask;
using FocusBoard.Server.Features.Tasks.DeleteTask;
using FocusBoard.Server.Features.Tasks.GetTasks;
using FocusBoard.Server.Features.Tasks.UpdateTask;

namespace FocusBoard.Server.Extensions;

public static class FeatureExtensions
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        // ── Валидаторы (сканирование) ─────────────────────────
        services.AddValidatorsFromAssemblyContaining<Program>(
            includeInternalTypes: true);

        // ── Auth ──────────────────────────────────────────────
        services.AddScoped<RegisterHandler>();
        services.AddScoped<LoginHandler>();

        // ── Projects ──────────────────────────────────────────
        services.AddScoped<CreateProjectHandler>();
        services.AddScoped<GetProjectsHandler>();
        services.AddScoped<UpdateProjectHandler>();
        services.AddScoped<DeleteProjectHandler>();

        // ── Tasks ─────────────────────────────────────────────
        services.AddScoped<CreateTaskHandler>();
        services.AddScoped<GetTasksHandler>();
        services.AddScoped<UpdateTaskHandler>();
        services.AddScoped<DeleteTaskHandler>();

        // ── Tags ──────────────────────────────────────────────
        services.AddScoped<GetTagsHandler>();
        services.AddScoped<CreateTagHandler>();
        services.AddScoped<UpdateTagHandler>();
        services.AddScoped<DeleteTagHandler>();

        // ── Sessions ──────────────────────────────────────────
        services.AddScoped<StartSessionHandler>();
        services.AddScoped<CompleteSessionHandler>();
        services.AddScoped<InterruptSessionHandler>();
        services.AddScoped<SkipSessionHandler>();
        services.AddScoped<PauseSessionHandler>();
        services.AddScoped<ResumeSessionHandler>();
        services.AddScoped<GetActiveSessionHandler>();
        services.AddScoped<HeartbeatSessionHandler>();

        // ── Settings ──────────────────────────────────────────
        services.AddScoped<GetSettingsHandler>();
        services.AddScoped<UpdateSettingsHandler>();

        // ── Stats ─────────────────────────────────────────────
        services.AddScoped<GetStatsHandler>();

        return services;
    }
}