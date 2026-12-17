using AlignRoute.Planner.Models;

namespace AlignRoute.Planner.Solvers;

public static class SingleDaySolver
{
    private record Candidate(Attraction Attraction, int Score, HashSet<int> YesParticipantIds);

    public static SolverResult Solve(SolverInput input)
    {
        if (input.DailyBudgetMinutes <= 0 || input.Attractions.Count == 0 || input.Participants.Count == 0)
        {
            return new SolverResult([], 0, 0, 0);
        }

        var candidates = BuildQualifiedCandidates(input);
        if (candidates.Count == 0)
        {
            return new SolverResult([], 0, 0, 0);
        }

        var best = new SolverResult([], 0, 0, 0);
        var selected = new List<Candidate>();

        BacktrackSolving(
            candidates,
            index: 0,
            budgetMinutes: input.DailyBudgetMinutes,
            selected,
            currMinutes: 0,
            currScore: 0,
            ref best);

        return best;
    }

    private static List<Candidate> BuildQualifiedCandidates(SolverInput input)
    {
        var validParticipantIds = input.Participants
            .Select(p => p.Id)
            .ToHashSet();

        // Ostatni głos danego uczestnika dla danej atrakcji (zabezpieczenie przed duplikatami)
        var latestVotes = new Dictionary<(int ParticipantId, int AttractionId), VoteDecision>();
        foreach (var vote in input.Votes)
        {
            if (validParticipantIds.Contains(vote.ParticipantId))
            {
                latestVotes[(vote.ParticipantId, vote.AttractionId)] = vote.Decision;
            }
        }

        var candidates = new List<Candidate>();

        foreach (var attraction in input.Attractions.OrderBy(a => a.Id))
        {
            if (attraction.VisitMinutes <= 0 || attraction.VisitMinutes > input.DailyBudgetMinutes)
            {
                continue;
            }

            var yesParticipants = new HashSet<int>();
            int noCount = 0;

            foreach (var ((participantId, attractionId), decision) in latestVotes)
            {
                if (attractionId != attraction.Id)
                {
                    continue;
                }

                if (decision == VoteDecision.Yes)
                {
                    yesParticipants.Add(participantId);
                }
                else if (decision == VoteDecision.No)
                {
                    noCount++;
                }
            }

            int yesCount = yesParticipants.Count;

            // Kwalifikacja: przynajmniej jedno "Tak" i nie więcej "Nie" niż "Tak"
            if (yesCount >= 1 && yesCount >= noCount)
            {
                int score = yesCount - noCount;
                candidates.Add(new Candidate(attraction, score, yesParticipants));
            }
        }

        return candidates;
    }

    private static void BacktrackSolving(
        IReadOnlyList<Candidate> candidates,
        int index,
        int budgetMinutes,
        List<Candidate> selected,
        int currMinutes,
        int currScore,
        ref SolverResult best)
    {
        if (index == candidates.Count)
        {
            int satisfiedParticipants = selected
                .SelectMany(c => c.YesParticipantIds)
                .Distinct()
                .Count();

            if (IsBetter(satisfiedParticipants, currScore, currMinutes, selected, best))
            {
                best = new SolverResult(
                    selected.Select(c => c.Attraction).ToList(),
                    currMinutes,
                    satisfiedParticipants,
                    currScore);
            }

            return;
        }

        var candidate = candidates[index];
        int minutes = candidate.Attraction.VisitMinutes;

        // Gałąź 1: bierzemy atrakcję (jeśli mieści się w limicie czasu)
        if (currMinutes + minutes <= budgetMinutes)
        {
            selected.Add(candidate);

            BacktrackSolving(
                candidates,
                index + 1,
                budgetMinutes,
                selected,
                currMinutes + minutes,
                currScore + candidate.Score,
                ref best);

            selected.RemoveAt(selected.Count - 1);
        }

        // Gałąź 2: pomijamy atrakcję
        BacktrackSolving(
            candidates,
            index + 1,
            budgetMinutes,
            selected,
            currMinutes,
            currScore,
            ref best);
    }

    private static bool IsBetter(
        int satisfiedParticipants,
        int currScore,
        int currMinutes,
        IReadOnlyList<Candidate> selected,
        SolverResult best)
    {
        // 1. Priorytet: ilu uczestników dostaje przynajmniej jedno swoje "Tak"
        if (satisfiedParticipants != best.SatisfiedParticipants)
        {
            return satisfiedParticipants > best.SatisfiedParticipants;
        }

        // 2. Priorytet: suma punktów grupy (Yes - No)
        if (currScore != best.TotalGroupScore)
        {
            return currScore > best.TotalGroupScore;
        }

        // 3. Remis: krótszy łączny czas zwiedzania (przy takim samym wyniku)
        if (currMinutes != best.TotalMinutes)
        {
            return currMinutes < best.TotalMinutes;
        }

        // 4. Deterministyczny tie-breaker po posortowanych ID atrakcji
        int minLen = Math.Min(selected.Count, best.Selected.Count);
        for (int i = 0; i < minLen; i++)
        {
            int cmp = selected[i].Attraction.Id.CompareTo(best.Selected[i].Id);
            if (cmp != 0)
            {
                return cmp < 0;
            }
        }

        return selected.Count < best.Selected.Count;
    }
}
