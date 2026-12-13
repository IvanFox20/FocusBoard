using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Features.Settings.UpdateSettings;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Isolation;

public class SettingsIsolationTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetSettingsHandler _get;
    private readonly UpdateSettingsHandler _update;
    private readonly int _aliceId;
    private readonly int _bobId;

    public SettingsIsolationTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();

        _get = new GetSettingsHandler(_testDb.Db, _cache);
        _update = new UpdateSettingsHandler(_testDb.Db, _cache);

        _aliceId = _testDb.CreateUserAsync("alice@test.com").GetAwaiter().GetResult();
        _bobId = _testDb.CreateUserAsync("bob@test.com").GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task UpdateSettings_affects_only_current_user()
    {
        await _update.Handle(_aliceId,
            new UpdateSettingsRequest(50, 10, 20, 3, true, true,
                WeekStartDay.Sunday, false, BellVolume: 80),
            CancellationToken.None);

        var aliceSettings = await _get.Handle(_aliceId, CancellationToken.None);
        var bobSettings = await _get.Handle(_bobId, CancellationToken.None);

        Assert.Equal(50, aliceSettings.FocusDurationMinutes);
        Assert.False(aliceSettings.ShowCat);
        Assert.Equal(80, aliceSettings.BellVolume);

        Assert.Equal(25, bobSettings.FocusDurationMinutes);
        Assert.True(bobSettings.ShowCat);
        Assert.Equal(60, bobSettings.BellVolume);
    }

    [Fact]
    public async Task Settings_cache_is_per_user()
    {
        // Оба пользователя попадают в кэш.
        await _get.Handle(_aliceId, CancellationToken.None);
        await _get.Handle(_bobId, CancellationToken.None);

        await _update.Handle(_aliceId,
            new UpdateSettingsRequest(50, 10, 20, 3, false, false,
                WeekStartDay.Monday, true, BellVolume: 90),
            CancellationToken.None);

        var bobSettings = await _get.Handle(_bobId, CancellationToken.None);
        Assert.Equal(25, bobSettings.FocusDurationMinutes);
        Assert.Equal(60, bobSettings.BellVolume);
    }
}