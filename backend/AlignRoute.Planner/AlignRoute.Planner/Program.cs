using AlignRoute.Planner.Models;
using AlignRoute.Planner.Solvers;

Console.OutputEncoding = System.Text.Encoding.UTF8;

RunScenario1_RomeDayBudget();
RunScenario2_MinorityProtection();
RunScenario3_MajorityRejectedIsExcluded();

static void RunScenario1_RomeDayBudget()
{
    var participants = new List<Participant>
    {
        new(1, "Ania"),
        new(2, "Bartek"),
        new(3, "Celina"),
        new(4, "Dawid")
    };

    var attractions = new List<Attraction>
    {
        new(1, "Koloseum", 120),
        new(2, "Forum Romanum", 150),
        new(3, "Panteon", 45),
        new(4, "Fontanna di Trevi", 30),
        new(5, "Muzea Watykańskie", 180),
        new(6, "Bazylika Santa Maria Maggiore", 40)
    };

    var votes = new List<Vote>
    {
        // Koloseum: 3 Tak, 0 Nie -> +3
        new(1, 1, VoteDecision.Yes),
        new(2, 1, VoteDecision.Yes),
        new(3, 1, VoteDecision.Yes),
        new(4, 1, VoteDecision.Skip),

        // Forum Romanum: 2 Tak, 1 Nie -> +1
        new(1, 2, VoteDecision.Yes),
        new(2, 2, VoteDecision.Yes),
        new(3, 2, VoteDecision.No),
        new(4, 2, VoteDecision.Skip),

        // Panteon: 3 Tak, 0 Nie -> +3
        new(1, 3, VoteDecision.Yes),
        new(2, 3, VoteDecision.Yes),
        new(3, 3, VoteDecision.Skip),
        new(4, 3, VoteDecision.Yes),

        // Fontanna di Trevi: 4 Tak, 0 Nie -> +4
        new(1, 4, VoteDecision.Yes),
        new(2, 4, VoteDecision.Yes),
        new(3, 4, VoteDecision.Yes),
        new(4, 4, VoteDecision.Yes),

        // Muzea Watykańskie: 2 Tak, 1 Nie -> +1
        new(1, 5, VoteDecision.Yes),
        new(2, 5, VoteDecision.No),
        new(3, 5, VoteDecision.Yes),
        new(4, 5, VoteDecision.Skip),

        // Bazylika Santa Maria Maggiore: 2 Tak, 0 Nie -> +2
        new(1, 6, VoteDecision.Skip),
        new(2, 6, VoteDecision.Yes),
        new(3, 6, VoteDecision.Skip),
        new(4, 6, VoteDecision.Yes)
    };

    var input = new SolverInput(
        DailyBudgetMinutes: 250,
        Participants: participants,
        Attractions: attractions,
        Votes: votes);

    var result = SingleDaySolver.Solve(input);
    PrintResult("Scenariusz 1: Rzym — wybór zestawu w limicie 250 min", input, result);
}

static void RunScenario2_MinorityProtection()
{
    var participants = new List<Participant>
    {
        new(1, "Ania"),
        new(2, "Bartek"),
        new(3, "Celina")
    };

    var attractions = new List<Attraction>
    {
        new(1, "Koloseum", 120),
        new(2, "Panteon", 60),
        new(3, "Galeria Borghese", 60)
    };

    var votes = new List<Vote>
    {
        // Koloseum: Ania + Bartek (+2)
        new(1, 1, VoteDecision.Yes),
        new(2, 1, VoteDecision.Yes),
        new(3, 1, VoteDecision.Skip),

        // Panteon: Ania + Bartek (+2)
        new(1, 2, VoteDecision.Yes),
        new(2, 2, VoteDecision.Yes),
        new(3, 2, VoteDecision.Skip),

        // Galeria Borghese: jedyne "Tak" Celiny (+1)
        new(1, 3, VoteDecision.Skip),
        new(2, 3, VoteDecision.Skip),
        new(3, 3, VoteDecision.Yes)
    };

    // {Koloseum, Panteon} = 4 pkt, ale tylko 2/3 zadowolonych osób
    // {Koloseum, Galeria Borghese} = 3 pkt, ale 3/3 zadowolonych osób -> WYGRYWA!
    var input = new SolverInput(
        DailyBudgetMinutes: 180,
        Participants: participants,
        Attractions: attractions,
        Votes: votes);

    var result = SingleDaySolver.Solve(input);
    PrintResult("Scenariusz 2: Ochrona jedynego 'Tak' (sprawiedliwość > punkty)", input, result);
}

static void RunScenario3_MajorityRejectedIsExcluded()
{
    var participants = new List<Participant>
    {
        new(1, "Ania"),
        new(2, "Bartek"),
        new(3, "Celina")
    };

    var attractions = new List<Attraction>
    {
        new(1, "Zamek Świętego Anioła", 90),
        new(2, "Muzeum Figur Woskowych", 45)
    };

    var votes = new List<Vote>
    {
        // Zamek: 2 Tak, 0 Nie -> +2 (wchodzi)
        new(1, 1, VoteDecision.Yes),
        new(2, 1, VoteDecision.Yes),
        new(3, 1, VoteDecision.Skip),

        // Muzeum Figur Woskowych: 1 Tak, 2 Nie -> -1 (odrzucone mimo wolnego czasu!)
        new(1, 2, VoteDecision.No),
        new(2, 2, VoteDecision.No),
        new(3, 2, VoteDecision.Yes)
    };

    var input = new SolverInput(
        DailyBudgetMinutes: 300,
        Participants: participants,
        Attractions: attractions,
        Votes: votes);

    var result = SingleDaySolver.Solve(input);
    PrintResult("Scenariusz 3: Przewaga 'Nie' wyklucza atrakcję mimo wolnego czasu", input, result);
}

static void PrintResult(string title, SolverInput input, SolverResult result)
{
    Console.WriteLine(new string('=', 65));
    Console.WriteLine(title);
    Console.WriteLine(new string('-', 65));
    Console.WriteLine($"Limit dnia: {input.DailyBudgetMinutes} min | Uczestnicy: {input.Participants.Count}");
    Console.WriteLine();

    if (result.Selected.Count == 0)
    {
        Console.WriteLine("Brak wybranych atrakcji.");
    }
    else
    {
        Console.WriteLine("Wybrane atrakcje:");
        foreach (var attraction in result.Selected)
        {
            int yes = input.Votes.Count(v => v.AttractionId == attraction.Id && v.Decision == VoteDecision.Yes);
            int no = input.Votes.Count(v => v.AttractionId == attraction.Id && v.Decision == VoteDecision.No);
            Console.WriteLine($"  - [{attraction.Id}] {attraction.Name} ({attraction.VisitMinutes} min) | {yes} Tak, {no} Nie (pkt: {yes - no:+#;-#;0})");
        }
    }

    Console.WriteLine();
    Console.WriteLine($"Łączny czas:           {result.TotalMinutes} / {input.DailyBudgetMinutes} min (zostało {input.DailyBudgetMinutes - result.TotalMinutes} min)");
    Console.WriteLine($"Zadowoleni uczestnicy: {result.SatisfiedParticipants} / {input.Participants.Count}");
    Console.WriteLine($"Punkty grupy:          {result.TotalGroupScore}");
    Console.WriteLine();
}
