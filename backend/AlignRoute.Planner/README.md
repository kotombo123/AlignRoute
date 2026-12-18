# AlignRoute.Planner — Etap 1 (Single-Day Solver)

Prototyp deterministycznego solvera C# (`.NET 10`) dla jednego dnia wycieczki grupowej.

## Wymagania

- `.NET 10 SDK`

## Uruchomienie

Z katalogu głównego repozytorium:

```bash
dotnet run --project backend/AlignRoute.Planner/AlignRoute.Planner/AlignRoute.Planner.csproj
```

## Zasady działania solvera

1. **Kwalifikacja atrakcji:** `Yes = +1`, `No = -1`, `Skip = 0`. Do wyboru trafiają wyłącznie atrakcje z `Yes >= 1` oraz `Yes >= No`, mieszczące się w budżecie dnia (`VisitMinutes <= DailyBudgetMinutes`).
2. **Ograniczenie twarde:** suma czasów zwiedzania wybranych atrakcji nie przekracza `DailyBudgetMinutes`.
3. **Cel leksykograficzny (porównywanie wykonalnych zestawów):**
   1. Maksymalizacja liczby unikalnych uczestników, którzy dostają przynajmniej jedno swoje „Tak” (ochrona mniejszości).
   2. Maksymalizacja sumy punktów grupy (`Yes - No`).
   3. Przy remisie: krótszy łączny czas zwiedzania, a następnie deterministyczny tie-breaker po posortowanych `Id` atrakcji.

## Scenariusze demonstracyjne (`Program.cs`)

Uruchomienie wypisuje wynik dla 3 przypadków:
1. **Rzym (limit 250 min, 4 uczestników)** — wybór optymalnego zestawu atrakcji mieszczącego się w budżecie dnia (wybrane miejsca, łączny czas, punkty, pokrycie uczestników).
2. **Ochrona jedynego „Tak” (limit 180 min, 3 uczestników)** — zestaw dający 3/3 zadowolonych uczestników wygrywa z wyżej punktowanym zestawem, który zostawiłby jedną osobę bez żadnego „Tak”.
3. **Przewaga „Nie” (limit 300 min, 3 uczestników)** — atrakcja z przewagą głosów „Nie” nie wchodzi do planu mimo wolnego czasu.
