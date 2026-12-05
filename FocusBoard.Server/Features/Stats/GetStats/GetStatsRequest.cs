namespace FocusBoard.Server.Features.Stats.GetStats;

public record GetStatsRequest(
    string Period,                 // "week" | "month" | "year"
    int TimezoneOffsetMinutes);    // +180 для Москвы (UTC+3)