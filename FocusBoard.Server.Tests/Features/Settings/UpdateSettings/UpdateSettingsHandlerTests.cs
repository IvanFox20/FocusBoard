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
    private readonly int _userId;

    public UpdateSettingsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new UpdateSettingsHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_updates_all_fields()
    {
        var request = new UpdateSettingsRequest(50, 10, 20, 3, true, true,
            WeekStartDay.Sunday, false, BellVolume: 75);

        var dto = await _handler.Handle(_userId, request, CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.False(dto.ShowCat);
        Assert.Equal(75, dto.BellVolume);

        var saved = await _testDb.Db.UserSettings.FirstAsync(s => s.UserId == _userId);
        Assert.Equal(50, saved.FocusDurationMinutes);
        Assert.Equal(75, saved.BellVolume);
    }

    [Fact]
    public async Task Handle_does_not_affect_other_users_settings()
    {
        var otherUserId = await _testDb.CreateUserAsync("other@test.com");

        await _handler.Handle(_userId,
            new UpdateSettingsRequest(50, 10, 20, 3, true, true, WeekStartDay.Sunday, false,
                BellVolume: 75),
            CancellationToken.None);

        var otherSettings = await _testDb.Db.UserSettings.FirstAsync(s => s.UserId == otherUserId);
        Assert.Equal(25, otherSettings.FocusDurationMinutes);
        Assert.True(otherSettings.ShowCat);
        Assert.Equal(60, otherSettings.BellVolume);
    }

    [Fact]
    public async Task Handle_invalidates_settings_cache()
    {
        await _handler.Handle(_userId,
            new UpdateSettingsRequest(50, 10, 20, 3, false, false, WeekStartDay.Monday, true,
                BellVolume: 60),
            CancellationToken.None);

        Assert.Contains(CacheKeys.SettingsCurrent(_userId), _cache.RemovedKeys);
    }

    [Fact]
    public async Task Handle_invalidates_stats_when_week_start_changes()
    {
        await _handler.Handle(_userId,
            new UpdateSettingsRequest(25, 5, 15, 4, false, false, WeekStartDay.Sunday, true,
                BellVolume: 60),
            CancellationToken.None);

        Assert.Contains(CacheKeys.StatsTag(_userId), _cache.RemovedTags);
    }

    [Fact]
    public async Task Handle_does_not_invalidate_stats_when_only_durations_change()
    {
        await _handler.Handle(_userId,
            new UpdateSettingsRequest(50, 10, 20, 3, false, false, WeekStartDay.Monday, true,
                BellVolume: 60),
            CancellationToken.None);

        Assert.DoesNotContain(CacheKeys.StatsTag(_userId), _cache.RemovedTags);
    }
}