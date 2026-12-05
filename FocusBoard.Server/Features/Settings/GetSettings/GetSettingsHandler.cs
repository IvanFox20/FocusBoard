using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Settings.GetSettings;

public class GetSettingsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SettingsDto> Handle(CancellationToken ct)
    {
        return await cache.GetOrCreateAsync(
            CacheKeys.SettingsCurrent,
            async token =>
            {
                var settings = await db.UserSettings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(token);

                // На случай, если запись удалили вручную — создаём дефолт
                if (settings is null)
                {
                    settings = new UserSettings();
                    db.UserSettings.Add(settings);
                    await db.SaveChangesAsync(token);
                }

                return new SettingsDto(
                    settings.FocusDurationMinutes,
                    settings.ShortBreakMinutes,
                    settings.LongBreakMinutes,
                    settings.SessionsBeforeLongBreak,
                    settings.AutoStartBreak,
                    settings.AutoStartNextFocus,
                    settings.WeekStartDay,
                    settings.ShowCat);
            },
            cancellationToken: ct);
    }
}