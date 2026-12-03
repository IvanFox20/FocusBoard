using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusBoard.Server.Data.Configurations;

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");
        builder.HasKey(s => s.Id);

        // Singleton: всегда Id = 1
        builder.Property(s => s.Id).ValueGeneratedNever();

        // Дефолтные значения на уровне БД — на случай, если запись создаётся вручную
        builder.Property(s => s.FocusDurationMinutes).HasDefaultValue(25);
        builder.Property(s => s.ShortBreakMinutes).HasDefaultValue(5);
        builder.Property(s => s.LongBreakMinutes).HasDefaultValue(15);
        builder.Property(s => s.SessionsBeforeLongBreak).HasDefaultValue(4);
    }
}