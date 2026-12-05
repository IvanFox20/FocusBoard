using FocusBoard.Server.Features.Settings.GetSettings;
using FocusBoard.Server.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Features.Settings.GetSettings;

public class GetSettingsHandlerTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly GetSettingsHandler _handler;

    public GetSettingsHandlerTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();
        _handler = new GetSettingsHandler(_testDb.Db, _cache);
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Handle_returns_defaults_when_no_record_exists()
    {
        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Equal(25, dto.FocusDurationMinutes);
        Assert.Equal(5, dto.ShortBreakMinutes);
        Assert.Equal(15, dto.LongBreakMinutes);
        Assert.Equal(4, dto.SessionsBeforeLongBreak);
        Assert.False(dto.AutoStartBreak);
        Assert.False(dto.AutoStartNextFocus);
    }

    [Fact]
    public async Task Handle_creates_default_record_when_none_exists()
    {
        await _handler.Handle(CancellationToken.None);

        var count = await _testDb.Db.UserSettings.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Handle_returns_existing_settings()
    {
        _testDb.Db.UserSettings.Add(new UserSettings
        {
            FocusDurationMinutes = 50,
            ShortBreakMinutes = 10,
            LongBreakMinutes = 30,
            SessionsBeforeLongBreak = 3,
            AutoStartBreak = true,
            AutoStartNextFocus = true
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Equal(50, dto.FocusDurationMinutes);
        Assert.Equal(10, dto.ShortBreakMinutes);
        Assert.Equal(30, dto.LongBreakMinutes);
        Assert.Equal(3, dto.SessionsBeforeLongBreak);
        Assert.True(dto.AutoStartBreak);
        Assert.True(dto.AutoStartNextFocus);
    }

    [Fact]
    public async Task Handle_does_not_create_duplicate_record_on_repeat()
    {
        await _handler.Handle(CancellationToken.None);
        await _handler.Handle(CancellationToken.None);

        var count = await _testDb.Db.UserSettings.CountAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Handle_returns_week_start_day_from_settings()
    {
        _testDb.Db.UserSettings.Add(new UserSettings
        {
            WeekStartDay = WeekStartDay.Sunday
        });
        await _testDb.Db.SaveChangesAsync();

        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Equal(WeekStartDay.Sunday, dto.WeekStartDay);
    }

    [Fact]
    public async Task Handle_returns_monday_as_default_week_start_day()
    {
        var dto = await _handler.Handle(CancellationToken.None);

        Assert.Equal(WeekStartDay.Monday, dto.WeekStartDay);
    }
}