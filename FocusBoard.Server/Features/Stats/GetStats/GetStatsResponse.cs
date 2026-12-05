namespace FocusBoard.Server.Features.Stats.GetStats;

public record GetStatsResponse(
    string Period,
    DateTimeOffset From,
    DateTimeOffset To,
    int TotalFocusSeconds,          // за период
    int DayStreak,                  // all-time, текущий
    int DaysAccessed,               // all-time, всего дней с фокусом
    List<StatsBucketDto> Buckets);

public record StatsBucketDto(
    string Label,
    DateTimeOffset From,
    DateTimeOffset To,
    int TotalSeconds,
    List<StatsSegmentDto> Segments);

public record StatsSegmentDto(
    int? ProjectId,
    string ProjectName,
    string ProjectColor,
    int Seconds);