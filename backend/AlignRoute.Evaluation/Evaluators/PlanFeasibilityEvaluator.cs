using AlignRoute.Evaluation.Models;

namespace AlignRoute.Evaluation.Evaluators;

public sealed record FeasibilityResult(
    bool IsValid,
    IReadOnlyList<DayFeasibility> Days);

public sealed record DayFeasibility(
    int Day,
    int TotalMinutes,
    int BudgetMinutes,
    int OverageMinutes)
{
    public bool IsValid => OverageMinutes <= 0;
}

public static class PlanFeasibilityEvaluator
{
    public static FeasibilityResult Evaluate(ItineraryPlan plan)
    {
        int dailyBudget = plan.DailyHours * 60 - plan.MealBreakMinutes - plan.BufferMinutes;

        var days = plan.Plan.Select(day =>
        {
            int total = day.Attractions.Sum(a => a.DurationMinutes + a.TravelMinutesFromPrev);
            int overage = total - dailyBudget;
            return new DayFeasibility(day.Day, total, dailyBudget, overage);
        }).ToList();

        return new FeasibilityResult(days.All(d => d.IsValid), days);
    }

    public static string Summarize(FeasibilityResult result)
    {
        var lines = result.Days.Select(d => d.IsValid
            ? $"  Dzień {d.Day}: OK ({d.TotalMinutes} / {d.BudgetMinutes} min)"
            : $"  Dzień {d.Day}: FAIL — przekroczono o {d.OverageMinutes} minut ({d.TotalMinutes} / {d.BudgetMinutes} min)");

        var status = result.IsValid ? "OK" : "FAIL";
        return $"[{status}]\n{string.Join('\n', lines)}";
    }
}
