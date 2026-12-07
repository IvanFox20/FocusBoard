using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusBoard.Server.Data.Configurations;

public class PomodoroSessionConfiguration : IEntityTypeConfiguration<PomodoroSession>
{
    public void Configure(EntityTypeBuilder<PomodoroSession> builder)
    {
        builder.ToTable("PomodoroSessions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Mode).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(s => s.StartedAt).IsRequired();
        builder.Property(s => s.PlannedDurationSeconds).IsRequired();

        // ── User: каскад (удаление юзера → его сессии) ─────────
        builder.Property(s => s.UserId).IsRequired();
        builder.HasOne(s => s.User)
               .WithMany(u => u.Sessions)
               .HasForeignKey(s => s.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // ── Task: NoAction ────────────────────────────────────
        // Cascade через UserId + SetNull через TaskId → multiple cascade paths,
        // SQL Server не разрешает. Поэтому TaskItemId = NoAction.
        // При удалении задачи/проекта DeleteTaskHandler/DeleteProjectHandler
        // явно обнуляют TaskItemId у связанных сессий перед Remove.
        builder.HasOne(s => s.TaskItem)
               .WithMany(t => t.PomodoroSessions)
               .HasForeignKey(s => s.TaskItemId)
               .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.StartedAt);
        builder.HasIndex(s => new { s.UserId, s.Status });
        builder.HasIndex(s => new { s.TaskItemId, s.Status, s.Mode });
    }
}