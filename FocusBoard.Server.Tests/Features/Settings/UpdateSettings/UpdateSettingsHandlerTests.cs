using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Settings.UpdateSettings;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Settings.UpdateSettings;

public class UpdateSettingsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly UpdateSettingsHandler _handler;

    public UpdateSettingsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateSettingsHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_updates_all_fields()
    {
        _testDb.Db.UserSettings.Add(new UserSettings());
        await _testDb.Db.SaveChangesAsync();

        var request = new UpdateSettingsRequest(
            FocusDurationMinutes: 50,
            ShortBreakMinutes: 10,
            LongBreakMinutes: 20,
            SessionsBeforeLongBreak: 3,
            AutoStartBreak: true,
            AutoStartNextFocus: true,
            WeekStartDay: WeekStartDay.Sunday,
            ShowCat: true);

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.Equal(10, dto.ShortBreakMinutes);
        Assert.Equal(20, dto.LongBreakMinutes);
        Assert.Equal(3, dto.SessionsBeforeLongBreak);
        Assert.True(dto.AutoStartBreak);
        Assert.True(dto.AutoStartNextFocus);
        Assert.Equal(WeekStartDay.Sunday, dto.WeekStartDay);

        var saved = await _testDb.Db.UserSettings.FirstAsync();
        Assert.Equal(50, saved.FocusDurationMinutes);
        Assert.True(saved.AutoStartBreak);
        Assert.Equal(WeekStartDay.Sunday, saved.WeekStartDay);
        Assert.True(dto.ShowCat);
    }

    [Fact]
    public async Task Handle_creates_record_if_missing()
    {
        var request = new UpdateSettingsRequest(
            50, 10, 20, 3, false, false, WeekStartDay.Saturday, ShowCat: true);

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.Equal(WeekStartDay.Saturday, dto.WeekStartDay);

        var count = await _testDb.Db.UserSettings.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Handle_invalidates_settings_cache()
    {
        _testDb.Db.UserSettings.Add(new UserSettings());
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(50, 10, 20, 3, false, false, WeekStartDay.Monday, ShowCat: true),
            CancellationToken.None);

        Assert.Contains(CacheKeys.SettingsCurrent, _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_preserves_existing_week_start_day_when_updating_other_fields()
    {
        _testDb.Db.UserSettings.Add(new UserSettings
        {
            WeekStartDay = WeekStartDay.Sunday
        });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(50, 10, 20, 3, false, false, WeekStartDay.Sunday, ShowCat: true),
            CancellationToken.None);

        var saved = await _testDb.Db.UserSettings.FirstAsync();
        Assert.Equal(WeekStartDay.Sunday, saved.WeekStartDay);
    }

    [Fact]
    public async Task Handle_changes_week_start_day()
    {
        _testDb.Db.UserSettings.Add(new UserSettings
        {
            WeekStartDay = WeekStartDay.Monday
        });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(25, 5, 15, 4, false, false, WeekStartDay.Sunday, ShowCat: true),
            CancellationToken.None);

        var saved = await _testDb.Db.UserSettings.FirstAsync();
        Assert.Equal(WeekStartDay.Sunday, saved.WeekStartDay);
    }

    [Fact]
    public async Task Handle_invalidates_stats_when_week_start_changes()
    {
        _testDb.Db.UserSettings.Add(new UserSettings { WeekStartDay = WeekStartDay.Monday });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(25, 5, 15, 4, false, false, WeekStartDay.Sunday, true),
            CancellationToken.None);

        Assert.Contains(CacheKeys.StatsTag, _cache.RemovedTags);
    }

    [Fact]
    public async Task Handle_does_not_invalidate_stats_when_only_durations_change()
    {
        _testDb.Db.UserSettings.Add(new UserSettings { WeekStartDay = WeekStartDay.Monday });
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(50, 10, 20, 3, true, true, WeekStartDay.Monday, true),
            CancellationToken.None);

        Assert.DoesNotContain(CacheKeys.StatsTag, _cache.RemovedTags);
    }
}