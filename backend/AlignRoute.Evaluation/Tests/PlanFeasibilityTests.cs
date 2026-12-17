using AlignRoute.Evaluation.Evaluators;
using AlignRoute.Evaluation.Models;
using AlignRoute.Evaluation.TestData;

namespace AlignRoute.Evaluation.Tests;

public sealed class PlanFeasibilityTests
{
    [Fact]
    public void ValidPlan_PassesFeasibilityCheck()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.ValidRomePlan);

        Assert.True(result.IsValid);
        Assert.All(result.Days, d => Assert.True(d.IsValid));
    }

    [Fact]
    public void OverbudgetPlan_FailsFeasibilityCheck_WithCorrectOverage()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.OverbudgetPlan);

        Assert.False(result.IsValid);

        var day1 = result.Days.First(d => d.Day == 1);
        Assert.False(day1.IsValid);
        Assert.Equal(390, day1.OverageMinutes); // 660 - 270 = 390
    }

    [Fact]
    public void OverbudgetPlan_SecondDayPassesFeasibilityCheck()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.OverbudgetPlan);

        var day2 = result.Days.First(d => d.Day == 2);
        Assert.True(day2.IsValid);
    }

    [Fact]
    public void EmptyDay_PassesFeasibilityCheck()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.EmptyDayPlan);

        var day1 = result.Days.First(d => d.Day == 1);
        Assert.True(day1.IsValid);
        Assert.Equal(0, day1.TotalMinutes);
    }

    [Fact]
    public void PlanExactlyOnBudget_Passes()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.ExactlyOnBudgetPlan);

        Assert.True(result.IsValid);
        Assert.Equal(0, result.Days[0].OverageMinutes);
    }

    [Fact]
    public void Summarize_ValidPlan_ContainsOkStatus()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.ValidRomePlan);
        var summary = PlanFeasibilityEvaluator.Summarize(result);

        Assert.Contains("[OK]", summary);
        Assert.DoesNotContain("FAIL", summary);
    }

    [Fact]
    public void Summarize_OverbudgetPlan_ContainsFailWithMinutes()
    {
        var result = PlanFeasibilityEvaluator.Evaluate(SamplePlans.OverbudgetPlan);
        var summary = PlanFeasibilityEvaluator.Summarize(result);

        Assert.Contains("[FAIL]", summary);
        Assert.Contains("390 minut", summary);
    }

    [Theory]
    [InlineData(6, 60, 30, 270)]
    [InlineData(9, 60, 30, 450)]
    [InlineData(12, 60, 30, 630)]
    public void DailyBudget_CalculatedCorrectly(int dailyHours, int mealBreak, int buffer, int expectedBudget)
    {
        var plan = new ItineraryPlan(
            Plan: [new DayPlan(1, null, [])],
            DailyHours: dailyHours,
            MealBreakMinutes: mealBreak,
            BufferMinutes: buffer);

        var result = PlanFeasibilityEvaluator.Evaluate(plan);

        Assert.Equal(expectedBudget, result.Days[0].BudgetMinutes);
    }
}
