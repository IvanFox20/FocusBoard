using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Settings.UpdateSettings;

public class UpdateSettingsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<SettingsDto> Handle(
        int userId,
        UpdateSettingsRequest request,
        CancellationToken ct)
    {
        var settings = await db.UserSettings
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);

        if (settings is null)
        {
            settings = new Domain.UserSettings { UserId = userId };
            db.UserSettings.Add(settings);
        }

        var weekStartChanged = settings.WeekStartDay != request.WeekStartDay;

        settings.FocusDurationMinutes = request.FocusDurationMinutes;
        settings.ShortBreakMinutes = request.ShortBreakMinutes;
        settings.LongBreakMinutes = request.LongBreakMinutes;
        settings.SessionsBeforeLongBreak = request.SessionsBeforeLongBreak;
        settings.AutoStartBreak = request.AutoStartBreak;
        settings.AutoStartNextFocus = request.AutoStartNextFocus;
        settings.WeekStartDay = request.WeekStartDay;
        settings.ShowCat = request.ShowCat;
        settings.BellVolume = request.BellVolume;

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.SettingsCurrent(userId), ct);

        if (weekStartChanged)
            await CacheKeys.InvalidateStats(cache, userId, ct);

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
    }
}