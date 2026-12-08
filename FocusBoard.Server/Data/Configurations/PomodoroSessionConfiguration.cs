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

        builder.Property(s => s.UserId).IsRequired();
        builder.HasOne(s => s.User)
               .WithMany(u => u.Sessions)
               .HasForeignKey(s => s.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // Cascade по UserId и SetNull по TaskId дают multiple cascade paths,
        // которые SQL Server не разрешает. Поэтому TaskItemId — NoAction,
        // а DeleteTaskHandler/DeleteProjectHandler обнуляют его вручную.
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