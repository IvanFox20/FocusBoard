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

        // При удалении задачи сессии остаются (null), чтобы не терять историю
        builder.HasOne(s => s.TaskItem)
               .WithMany(t => t.PomodoroSessions)
               .HasForeignKey(s => s.TaskItemId)
               .OnDelete(DeleteBehavior.SetNull);

        // Индексы под частые запросы
        builder.HasIndex(s => s.Status);            // GetActiveSession
        builder.HasIndex(s => s.StartedAt);         // будущая статистика по периодам
        builder.HasIndex(s => new { s.TaskItemId, s.Status, s.Mode }); // прогресс по задаче
    }
}