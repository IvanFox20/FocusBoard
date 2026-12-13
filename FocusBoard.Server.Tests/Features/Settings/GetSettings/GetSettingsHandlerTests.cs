using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Settings.GetSettings;

public class GetSettingsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetSettingsHandler _handler;
    private readonly int _userId;

    public GetSettingsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetSettingsHandler(_testDb.Db, _cache);
        _userId = _testDb.CreateUserAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_defaults()
    {
        var dto = await _handler.Handle(_userId, CancellationToken.None);
        Assert.Equal(25, dto.FocusDurationMinutes);
        Assert.Equal(5, dto.ShortBreakMinutes);
        Assert.Equal(15, dto.LongBreakMinutes);
        Assert.Equal(4, dto.SessionsBeforeLongBreak);
        Assert.True(dto.ShowCat);
        Assert.Equal(60, dto.BellVolume);
    }

    [Fact]
    public async Task Handle_returns_existing_settings()
    {
        var s = await _testDb.Db.UserSettings.FirstAsync(x => x.UserId == _userId);
        s.FocusDurationMinutes = 50;
        s.WeekStartDay = WeekStartDay.Sunday;
        s.BellVolume = 25;
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(_userId, CancellationToken.None);
        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.Equal(WeekStartDay.Sunday, dto.WeekStartDay);
        Assert.Equal(25, dto.BellVolume);
    }

    [Fact]
    public async Task Handle_creates_default_record_if_missing()
    {
        var settings = await _testDb.Db.UserSettings.FirstOrDefaultAsync(s => s.UserId == _userId);
        if (settings is not null)
        {
            _testDb.Db.UserSettings.Remove(settings);
            await _testDb.Db.SaveChangesAsync();
        }

        var dto = await _handler.Handle(_userId, CancellationToken.None);
        Assert.NotNull(dto);

        var created = await _testDb.Db.UserSettings.FirstOrDefaultAsync(s => s.UserId == _userId);
        Assert.NotNull(created);
        Assert.Equal(60, created.BellVolume);
    }
}