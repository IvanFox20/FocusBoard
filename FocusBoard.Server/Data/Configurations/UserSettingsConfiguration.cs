using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusBoard.Server.Data.Configurations;

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");
        builder.HasKey(s => s.UserId);

        builder.HasOne(s => s.User)
               .WithOne(u => u.Settings)
               .HasForeignKey<UserSettings>(s => s.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Property(s => s.FocusDurationMinutes).HasDefaultValue(25);
        builder.Property(s => s.ShortBreakMinutes).HasDefaultValue(5);
        builder.Property(s => s.LongBreakMinutes).HasDefaultValue(15);
        builder.Property(s => s.SessionsBeforeLongBreak).HasDefaultValue(4);
        builder.Property(s => s.ShowCat).HasDefaultValue(true);
        builder.Property(s => s.BellVolume).HasDefaultValue(60);

        builder.Property(s => s.WeekStartDay)
               .HasConversion<string>()
               .HasMaxLength(20)
               .HasDefaultValue(WeekStartDay.Monday);
    }
}