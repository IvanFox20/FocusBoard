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

        // Имя глобально уникально
        builder.HasIndex(t => t.Name).IsUnique();

        // Many-to-many Tag ↔ Project через TagProject.
        // При удалении проекта — удаляется только join-запись, тег остаётся.
        builder.HasMany(t => t.Projects)
               .WithMany(p => p.Tags)
               .UsingEntity<Dictionary<string, object>>(
                   "TagProject",
                   j => j.HasOne<Project>().WithMany()
                         .HasForeignKey("ProjectId")
                         .OnDelete(DeleteBehavior.Cascade),
                   j => j.HasOne<Tag>().WithMany()
                         .HasForeignKey("TagId")
                         .OnDelete(DeleteBehavior.Cascade),
                   j =>
                   {
                       j.ToTable("TagProject");
                       j.HasKey("TagId", "ProjectId");
                       j.HasIndex("ProjectId");
                   });

        // Many-to-many Tag ↔ TaskItem через TagTaskItem
        builder.HasMany(t => t.Tasks)
               .WithMany(t => t.Tags)
               .UsingEntity(j => j.ToTable("TagTaskItem"));
    }
}