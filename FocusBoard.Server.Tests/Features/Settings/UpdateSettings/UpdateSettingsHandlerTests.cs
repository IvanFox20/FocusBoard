using FocusBoard.Server.Common;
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

        var request = new UpdateSettingsRequest(50, 10, 20, 3, true, true);

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.Equal(10, dto.ShortBreakMinutes);
        Assert.Equal(20, dto.LongBreakMinutes);
        Assert.Equal(3, dto.SessionsBeforeLongBreak);
        Assert.True(dto.AutoStartBreak);
        Assert.True(dto.AutoStartNextFocus);

        var saved = await _testDb.Db.UserSettings.FirstAsync();
        Assert.Equal(50, saved.FocusDurationMinutes);
        Assert.True(saved.AutoStartBreak);
    }

    [Fact]
    public async Task Handle_creates_record_if_missing()
    {
        var request = new UpdateSettingsRequest(50, 10, 20, 3, false, false);

        var dto = await _handler.Handle(request, CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);

        var count = await _testDb.Db.UserSettings.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Handle_invalidates_settings_cache()
    {
        _testDb.Db.UserSettings.Add(new UserSettings());
        await _testDb.Db.SaveChangesAsync();

        await _handler.Handle(
            new UpdateSettingsRequest(50, 10, 20, 3, false, false),
            CancellationToken.None);

        Assert.Contains(CacheKeys.SettingsCurrent, _cache.RemovedKeys);
    }
}