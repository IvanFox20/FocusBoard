using FocusBoard.Server.Common;
using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Features.Stats.GetStats;

public class GetStatsHandler(AppDbContext db, HybridCache cache)
{
    public async Task<GetStatsResponse> Handle(GetStatsRequest request, CancellationToken ct)
    {
        var period = (request.Period ?? "week").ToLowerInvariant();
        if (period is not ("week" or "month" or "year")) period = "week";

        // Настройки и «сейчас» читаются ДО кэша, чтобы попасть в ключ:
        // при смене WeekStartDay или переходе через полночь ключ автоматически
        // сменится, и будет новый расчёт.
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        var weekStart = settings?.WeekStartDay ?? WeekStartDay.Monday;

        var tzOffset = TimeSpan.FromMinutes(request.TimezoneOffsetMinutes);
        var nowLocal = DateTimeOffset.UtcNow.ToOffset(tzOffset);

        var cacheKey = CacheKeys.Stats(
            period,
            request.TimezoneOffsetMinutes,
            weekStart,
            nowLocal);

        return await cache.GetOrCreateAsync(
            cacheKey,
            async token => await ComputeAsync(
                period, tzOffset, nowLocal, weekStart, token),
            tags: new[] { CacheKeys.StatsTag },
            cancellationToken: ct);
    }

    // ════════════════════════════════════════════════════════════
    // Core computation
    // ════════════════════════════════════════════════════════════

    private async Task<GetStatsResponse> ComputeAsync(
        string period,
        TimeSpan tzOffset,
        DateTimeOffset nowLocal,
        WeekStartDay weekStart,
        CancellationToken ct)
    {
        var (fromLocal, toLocal) = GetPeriodRange(period, nowLocal, tzOffset, weekStart);
        var fromUtc = fromLocal.ToUniversalTime();
        var toUtc = toLocal.ToUniversalTime();

        // 1. Фокус-сессии за период (завершённые, пропущенные, прерванные —
        //    всё, кроме Running, у которых есть ненулевое отработанное время)
        var periodSessions = await db.PomodoroSessions
            .AsNoTracking()
            .Where(s => s.Mode == SessionMode.Focus
                        && s.Status != SessionStatus.Running
                        && s.StartedAt >= fromUtc
                        && s.StartedAt < toUtc
                        && s.ActualDurationSeconds != null
                        && s.ActualDurationSeconds > 0)
            .Select(s => new
            {
                s.StartedAt,
                s.ActualDurationSeconds,
                ProjectId = s.TaskItem != null ? s.TaskItem.ProjectId : (int?)null,
                ProjectName = s.TaskItem != null ? s.TaskItem.Project.Name : null,
                ProjectColor = s.TaskItem != null ? s.TaskItem.Project.Color : null
            })
            .ToListAsync(ct);

        // 2. Все стартовые времена фокус-сессий — для DayStreak и DaysAccessed
        //    (all-time, без фильтра по периоду)
        var allFocusStartedAt = await db.PomodoroSessions
            .AsNoTracking()
            .Where(s => s.Mode == SessionMode.Focus)
            .Select(s => s.StartedAt)
            .ToListAsync(ct);

        var distinctDaysLocal = allFocusStartedAt
            .Select(d => d.ToOffset(tzOffset).Date)
            .Distinct()
            .ToHashSet();

        var daysAccessed = distinctDaysLocal.Count;
        var dayStreak = ComputeStreak(distinctDaysLocal, nowLocal.Date);

        // 3. Построить пустые бакеты
        var buckets = BuildBuckets(period, nowLocal, tzOffset, weekStart);

        // 4. Разложить сессии по бакетам и проектам
        foreach (var s in periodSessions)
        {
            var localTime = s.StartedAt.ToOffset(tzOffset);
            var bucket = buckets.FirstOrDefault(b =>
                localTime >= b.FromLocal && localTime < b.ToLocal);
            if (bucket is null) continue;

            var seconds = s.ActualDurationSeconds ?? 0;
            bucket.TotalSeconds += seconds;

            // Ключ — строка, чтобы не падать на null:
            // Dictionary<int?, ...>.TryGetValue(null, ...) бросает ArgumentNullException
            var projectKey = s.ProjectId?.ToString() ?? "none";

            if (!bucket.Segments.TryGetValue(projectKey, out var seg))
            {
                seg = new SegmentAccumulator
                {
                    ProjectId = s.ProjectId,
                    Name = s.ProjectName ?? "Без проекта",
                    Color = s.ProjectColor ?? "#9ca3af"
                };
                bucket.Segments[projectKey] = seg;
            }
            seg.Seconds += seconds;
        }

        // 5. Маппинг в DTO (сегменты — по убыванию времени, крупные «снизу»)
        var bucketDtos = buckets.Select(b => new StatsBucketDto(
            b.Label,
            b.FromLocal,
            b.ToLocal,
            b.TotalSeconds,
            b.Segments
                .OrderByDescending(kv => kv.Value.Seconds)
                .Select(kv => new StatsSegmentDto(
                    kv.Value.ProjectId,
                    kv.Value.Name,
                    kv.Value.Color,
                    kv.Value.Seconds))
                .ToList()
        )).ToList();

        var totalSeconds = bucketDtos.Sum(b => b.TotalSeconds);

        return new GetStatsResponse(
            period,
            fromLocal,
            toLocal,
            totalSeconds,
            dayStreak,
            daysAccessed,
            bucketDtos);
    }

    // ════════════════════════════════════════════════════════════
    // Period range
    // ════════════════════════════════════════════════════════════

    private static (DateTimeOffset From, DateTimeOffset To) GetPeriodRange(
        string period,
        DateTimeOffset nowLocal,
        TimeSpan tzOffset,
        WeekStartDay weekStart)
    {
        switch (period)
        {
            case "month":
                var firstOfMonth = new DateTime(nowLocal.Year, nowLocal.Month, 1);
                var firstOfNextMonth = firstOfMonth.AddMonths(1);
                return (new DateTimeOffset(firstOfMonth, tzOffset),
                        new DateTimeOffset(firstOfNextMonth, tzOffset));

            case "year":
                var jan1 = new DateTime(nowLocal.Year, 1, 1);
                var jan1Next = jan1.AddYears(1);
                return (new DateTimeOffset(jan1, tzOffset),
                        new DateTimeOffset(jan1Next, tzOffset));

            case "week":
            default:
                var startDow = ToDayOfWeek(weekStart);
                var daysBack = DaysFromWeekStart(nowLocal.DayOfWeek, startDow);
                var weekStartDate = nowLocal.Date.AddDays(-daysBack);
                return (new DateTimeOffset(weekStartDate, tzOffset),
                        new DateTimeOffset(weekStartDate.AddDays(7), tzOffset));
        }
    }

    // ════════════════════════════════════════════════════════════
    // Buckets
    // ════════════════════════════════════════════════════════════

    private static List<BucketAccumulator> BuildBuckets(
        string period,
        DateTimeOffset nowLocal,
        TimeSpan tzOffset,
        WeekStartDay weekStart)
    {
        var buckets = new List<BucketAccumulator>();
        var startDow = ToDayOfWeek(weekStart);

        switch (period)
        {
            case "month":
                {
                    // Календарные недели, начиная с выбранного дня.
                    // Может быть 4, 5 или 6 бакетов в зависимости от месяца.
                    var firstOfMonth = new DateTime(nowLocal.Year, nowLocal.Month, 1);
                    var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);

                    var daysBack = DaysFromWeekStart(firstOfMonth.DayOfWeek, startDow);
                    var cursor = firstOfMonth.AddDays(-daysBack);

                    var weekIndex = 1;
                    while (cursor <= lastOfMonth)
                    {
                        var weekEnd = cursor.AddDays(7);
                        buckets.Add(new BucketAccumulator
                        {
                            Label = FormatWeekLabel(cursor, weekEnd),
                            FromLocal = new DateTimeOffset(cursor, tzOffset),
                            ToLocal = new DateTimeOffset(weekEnd, tzOffset),
                        });
                        cursor = weekEnd;
                        weekIndex++;
                    }
                    break;
                }

            case "year":
                {
                    var labels = new[]
                    {
                    "Янв", "Фев", "Мар", "Апр", "Май", "Июн",
                    "Июл", "Авг", "Сен", "Окт", "Ноя", "Дек"
                };
                    for (int m = 1; m <= 12; m++)
                    {
                        var start = new DateTime(nowLocal.Year, m, 1);
                        var end = start.AddMonths(1);
                        buckets.Add(new BucketAccumulator
                        {
                            Label = labels[m - 1],
                            FromLocal = new DateTimeOffset(start, tzOffset),
                            ToLocal = new DateTimeOffset(end, tzOffset),
                        });
                    }
                    break;
                }

            case "week":
            default:
                {
                    var daysBack = DaysFromWeekStart(nowLocal.DayOfWeek, startDow);
                    var weekStartDate = nowLocal.Date.AddDays(-daysBack);
                    var labels = GetWeekDayLabels(weekStart);

                    for (int i = 0; i < 7; i++)
                    {
                        var date = weekStartDate.AddDays(i);
                        buckets.Add(new BucketAccumulator
                        {
                            Label = labels[i],
                            FromLocal = new DateTimeOffset(date, tzOffset),
                            ToLocal = new DateTimeOffset(date.AddDays(1), tzOffset),
                        });
                    }
                    break;
                }
        }

        return buckets;
    }

    // ════════════════════════════════════════════════════════════
    // Week helpers
    // ════════════════════════════════════════════════════════════

    private static DayOfWeek ToDayOfWeek(WeekStartDay w) => w switch
    {
        WeekStartDay.Monday => DayOfWeek.Monday,
        WeekStartDay.Saturday => DayOfWeek.Saturday,
        WeekStartDay.Sunday => DayOfWeek.Sunday,
        _ => DayOfWeek.Monday
    };

    /// <summary>
    /// Сколько дней назад от <paramref name="dow"/> до ближайшего
    /// <paramref name="weekStart"/>. Работает для любого стартового дня.
    /// </summary>
    private static int DaysFromWeekStart(DayOfWeek dow, DayOfWeek weekStart)
    {
        return ((int)dow - (int)weekStart + 7) % 7;
    }

    private static string[] GetWeekDayLabels(WeekStartDay w) => w switch
    {
        WeekStartDay.Monday => new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" },
        WeekStartDay.Saturday => new[] { "Сб", "Вс", "Пн", "Вт", "Ср", "Чт", "Пт" },
        WeekStartDay.Sunday => new[] { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" },
        _ => new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" }
    };

    /// <summary>
    /// Подпись недели в месячном отчёте:
    /// «1–7», «8–14», «29.11–5.12» (если неделя пересекает границу месяца).
    /// </summary>
    private static string FormatWeekLabel(DateTime from, DateTime toExclusive)
    {
        var to = toExclusive.AddDays(-1);
        if (from.Month == to.Month)
            return $"{from.Day}–{to.Day}";
        return $"{from.Day:00}.{from.Month:00}–{to.Day:00}.{to.Month:00}";
    }

    // ════════════════════════════════════════════════════════════
    // Streak
    // ════════════════════════════════════════════════════════════

    /// <summary>
    /// Consecutive days ending today (или вчера, если сегодня ещё нет фокуса).
    /// 0 — если и сегодня, и вчера нет фокуса.
    /// </summary>
    private static int ComputeStreak(HashSet<DateTime> days, DateTime today)
    {
        var check = today;
        if (!days.Contains(check))
        {
            check = today.AddDays(-1);
            if (!days.Contains(check)) return 0;
        }

        var streak = 0;
        while (days.Contains(check))
        {
            streak++;
            check = check.AddDays(-1);
        }
        return streak;
    }

    // ════════════════════════════════════════════════════════════
    // Accumulators
    // ════════════════════════════════════════════════════════════

    private sealed class BucketAccumulator
    {
        public required string Label { get; init; }
        public required DateTimeOffset FromLocal { get; init; }
        public required DateTimeOffset ToLocal { get; init; }
        public int TotalSeconds { get; set; }
        public Dictionary<string, SegmentAccumulator> Segments { get; } = new();
    }

    private sealed class SegmentAccumulator
    {
        public int? ProjectId { get; init; }
        public required string Name { get; init; }
        public required string Color { get; init; }
        public int Seconds { get; set; }
    }
}