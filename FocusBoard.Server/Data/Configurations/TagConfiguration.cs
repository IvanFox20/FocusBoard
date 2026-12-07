using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusBoard.Server.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("Tags");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).HasMaxLength(50).IsRequired();
        builder.Property(t => t.Color).HasMaxLength(7).IsRequired();
        builder.Property(t => t.IsGlobal).HasDefaultValue(false);

        // Имя уникально в рамках пользователя
        builder.HasIndex(t => new { t.UserId, t.Name }).IsUnique();

        builder.HasOne(t => t.User)
               .WithMany(u => u.Tags)
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // ── TagProject ─────────────────────────────────────────
        // ProjectId — Cascade (при удалении проекта join-записи удаляются автоматически)
        // TagId    — NoAction (иначе SQL Server ругается на multiple cascade paths:
        //            Users → Projects → TagProject и Users → Tags → TagProject).
        //            При удалении тега DeleteTagHandler делает tag.Projects.Clear(),
        //            и EF Core генерирует DELETE FROM TagProject вручную.
        builder.HasMany(t => t.Projects)
               .WithMany(p => p.Tags)
               .UsingEntity<Dictionary<string, object>>(
                   "TagProject",
                   j => j.HasOne<Project>()
                         .WithMany()
                         .HasForeignKey("ProjectId")
                         .OnDelete(DeleteBehavior.Cascade),
                   j => j.HasOne<Tag>()
                         .WithMany()
                         .HasForeignKey("TagId")
                         .OnDelete(DeleteBehavior.NoAction),
                   j =>
                   {
                       j.ToTable("TagProject");
                       j.HasKey("TagId", "ProjectId");
                       j.HasIndex("ProjectId");
                   });

        // ── TagTaskItem ────────────────────────────────────────
        // TaskId — Cascade (удаление задачи через DeleteTaskHandler — join-записи тоже)
        // TagId  — NoAction (та же причина; DeleteTagHandler делает tag.Tasks.Clear())
        builder.HasMany(t => t.Tasks)
               .WithMany(t => t.Tags)
               .UsingEntity<Dictionary<string, object>>(
                   "TagTaskItem",
                   j => j.HasOne<TaskItem>()
                         .WithMany()
                         .HasForeignKey("TaskId")
                         .OnDelete(DeleteBehavior.Cascade),
                   j => j.HasOne<Tag>()
                         .WithMany()
                         .HasForeignKey("TagId")
                         .OnDelete(DeleteBehavior.NoAction),
                   j =>
                   {
                       j.ToTable("TagTaskItem");
                       j.HasKey("TagId", "TaskId");
                       j.HasIndex("TaskId");
                   });
    }
}