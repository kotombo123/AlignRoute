namespace AlignRoute.Planner.Models;

public record SolverInput (
    int DailyBudgetMinutes,
    IReadOnlyList<Participant> Participants,
    IReadOnlyList<Attraction> Attractions,
    IReadOnlyList<Vote> Votes
);