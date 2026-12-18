namespace AlignRoute.Evaluation.Models;

public sealed record ItineraryPlan(
    IReadOnlyList<DayPlan> Plan,
    int DailyHours = 6,
    int MealBreakMinutes = 60,
    int BufferMinutes = 30);

public sealed record DayPlan(
    int Day,
    string? Date,
    IReadOnlyList<PlannedAttraction> Attractions);

public sealed record PlannedAttraction(
    string Name,
    int DurationMinutes,
    int TravelMinutesFromPrev = 0,
    bool IsIndoor = false);
