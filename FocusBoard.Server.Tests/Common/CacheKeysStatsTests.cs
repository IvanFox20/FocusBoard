using FocusBoard.Server.Common;
using FocusBoard.Server.Domain;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Common;

public class CacheKeysStatsTests
{
    private const int UserId = 42;

    [Fact]
    public void Stats_key_includes_user_period_tz_ws_and_date()
    {
        var now = new DateTimeOffset(2026, 12, 5, 15, 30, 0, TimeSpan.FromHours(3));

        var key = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Monday, now);

        Assert.Equal("stats:user=42:week:tz=180:ws=Monday:2026-12-05", key);
    }

    [Fact]
    public void Stats_key_for_month_uses_yyyy_MM()
    {
        var now = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        var key = CacheKeys.Stats(UserId, "month", 0, WeekStartDay.Sunday, now);
        Assert.Equal("stats:user=42:month:tz=0:ws=Sunday:2026-12", key);
    }

    [Fact]
    public void Stats_key_for_year_uses_yyyy()
    {
        var now = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        var key = CacheKeys.Stats(UserId, "year", 0, WeekStartDay.Monday, now);
        Assert.Equal("stats:user=42:year:tz=0:ws=Monday:2026", key);
    }

    [Fact]
    public void Stats_key_differs_for_different_users()
    {
        var now = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        var key1 = CacheKeys.Stats(1, "week", 180, WeekStartDay.Monday, now);
        var key2 = CacheKeys.Stats(2, "week", 180, WeekStartDay.Monday, now);
        Assert.NotEqual(key1, key2);
    }

    [Fact]
    public void Stats_key_differs_for_different_tz()
    {
        var now = DateTimeOffset.UtcNow;
        var key1 = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Monday, now);
        var key2 = CacheKeys.Stats(UserId, "week", 0, WeekStartDay.Monday, now);
        Assert.NotEqual(key1, key2);
    }

    [Fact]
    public void Stats_key_differs_for_different_week_start()
    {
        var now = DateTimeOffset.UtcNow;
        var key1 = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Monday, now);
        var key2 = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Sunday, now);
        Assert.NotEqual(key1, key2);
    }

    [Fact]
    public void Stats_key_differs_for_different_dates()
    {
        var key1 = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Monday,
            new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.FromHours(3)));
        var key2 = CacheKeys.Stats(UserId, "week", 180, WeekStartDay.Monday,
            new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.FromHours(3)));
        Assert.NotEqual(key1, key2);
    }

    [Fact]
    public void StatsTag_is_per_user()
    {
        var tag1 = CacheKeys.StatsTag(1);
        var tag2 = CacheKeys.StatsTag(2);
        Assert.NotEqual(tag1, tag2);
        Assert.Equal("stats:user=1", tag1);
        Assert.Equal("stats:user=2", tag2);
    }

    [Fact]
    public async Task InvalidateStats_removes_user_stats_tag()
    {
        var spy = new HybridCacheSpy();

        await CacheKeys.InvalidateStats(spy, UserId);

        Assert.Contains(CacheKeys.StatsTag(UserId), spy.RemovedTags);
    }

    [Fact]
    public async Task InvalidateStats_for_one_user_does_not_affect_another()
    {
        var spy = new HybridCacheSpy();

        await CacheKeys.InvalidateStats(spy, 1);
        await CacheKeys.InvalidateStats(spy, 2);

        Assert.Contains(CacheKeys.StatsTag(1), spy.RemovedTags);
        Assert.Contains(CacheKeys.StatsTag(2), spy.RemovedTags);
        Assert.DoesNotContain(CacheKeys.StatsTag(3), spy.RemovedTags);
    }
}