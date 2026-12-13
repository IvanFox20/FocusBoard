using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Settings.GetSettings;

public class GetSettingsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SettingsDto> Handle(int userId, CancellationToken ct)
    {
        var cacheKey = CacheKeys.SettingsCurrent(userId);

        return await cache.GetOrCreateAsync(cacheKey, async token =>
        {
            var settings = await db.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId, token);

            if (settings is null)
            {
                settings = new UserSettings { UserId = userId };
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
                settings.ShowCat,
                settings.BellVolume);
        }, cancellationToken: ct);
    }
}