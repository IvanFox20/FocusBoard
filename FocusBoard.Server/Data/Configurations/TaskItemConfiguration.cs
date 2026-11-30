using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusBoard.Server.Data.Configurations
{
    public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
    {
        public void Configure(EntityTypeBuilder<TaskItem> builder)
        {
            builder.ToTable("Tasks");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
            builder.Property(t => t.Description).HasMaxLength(2000);
            builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

            builder.HasIndex(t => new { t.ProjectId, t.SortOrder });
            builder.HasIndex(t => t.Status);
        }
    }
}
