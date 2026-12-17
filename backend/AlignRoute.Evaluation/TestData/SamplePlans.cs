using AlignRoute.Evaluation.Models;

namespace AlignRoute.Evaluation.TestData;

public static class SamplePlans
{
    public static readonly ItineraryPlan ValidRomePlan = new(
        Plan:
        [
            new DayPlan(1, "2026-12-20",
            [
                new PlannedAttraction("Koloseum", DurationMinutes: 120, TravelMinutesFromPrev: 0),
                new PlannedAttraction("Forum Romanum", DurationMinutes: 90, TravelMinutesFromPrev: 10)
            ]),
            new DayPlan(2, "2026-12-21",
            [
                new PlannedAttraction("Zamek Świętego Anioła", DurationMinutes: 60, TravelMinutesFromPrev: 15),
                new PlannedAttraction("Panteon", DurationMinutes: 60, TravelMinutesFromPrev: 0)
            ])
        ]
    );

    // Plan z przekroczeniem — dzień 1 ma 660 min, budżet 270 min → FAIL o 390 min
    public static readonly ItineraryPlan OverbudgetPlan = new(
        Plan:
        [
            new DayPlan(1, "2026-12-20",
            [
                new PlannedAttraction("Koloseum", DurationMinutes: 300, TravelMinutesFromPrev: 0),
                new PlannedAttraction("Forum Romanum", DurationMinutes: 300, TravelMinutesFromPrev: 60)
            ]),
            new DayPlan(2, "2026-12-21",
            [
                new PlannedAttraction("Panteon", DurationMinutes: 90, TravelMinutesFromPrev: 20)
            ])
        ]
    );

    // Plan z zerową liczbą atrakcji w jednym dniu
    public static readonly ItineraryPlan EmptyDayPlan = new(
        Plan:
        [
            new DayPlan(1, "2026-12-20", []),
            new DayPlan(2, "2026-12-21",
            [
                new PlannedAttraction("Wawel", DurationMinutes: 120, TravelMinutesFromPrev: 0)
            ])
        ]
    );

    // Plan dokładnie na granicy — suma == budżet (270 min)
    public static readonly ItineraryPlan ExactlyOnBudgetPlan = new(
        Plan:
        [
            new DayPlan(1, "2026-12-20",
            [
                new PlannedAttraction("Rynek Główny", DurationMinutes: 270, TravelMinutesFromPrev: 0)
            ])
        ]
    );
}
