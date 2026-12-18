namespace AlignRoute.Planner.Models;

public record SolverResult(
    IReadOnlyList<Attraction> Selected,
    int TotalMinutes,
    int SatisfiedParticipants,
    int TotalGroupScore
);