# AlignRoute

AlignRoute pomaga grupie zaplanować wycieczkę. Organizator tworzy sesję, Explorer proponuje atrakcje, uczestnicy głosują, a aplikacja pokazuje wspólne wyniki.

## Pokaz na laboratoriach — etap 1

**Otwarcie pokazu**

> Chcemy ułożyć plan, który da się zrealizować w dostępnym czasie i który uwzględnia preferencje całej grupy. Dziś pokażemy, jak zbieramy głosy, skąd bierzemy czas zwiedzania, według jakich zasad wybieramy atrakcje i jak sprawdzamy gotowy plan.

Kolejność pokazu — Ziemek → Kamila → Konrad → Mateusz. Komendy uruchamiamy z katalogu głównego repozytorium.

### 1. Ziemek — wspólne głosowanie w aplikacji

**Cel**

> Plan ma uwzględniać głosy całej grupy. Już dziś backend zapisuje, kto zagłosował na którą atrakcję, zlicza `Yes` i `No`, a SignalR powiadamia uczestników o zmianach. Po świętach Planista pobierze z tej samej sesji głosy poszczególnych osób i połączy je z kartami po ID. Sumy wystarczają do pokazania wyniku grupy, a solver potrzebuje też wiedzieć, czy w planie znalazło się chociaż jedno „Tak” każdej osoby.

**Co pokazać**

1. Uruchom backend i Caddy według instrukcji poniżej. Otwórz [aplikację](http://localhost:8080) w dwóch kartach.
2. W pierwszej karcie utwórz sesję, np. dla Rzymu. W drugiej dołącz kodem pod inną nazwą.
3. Jako organizator kliknij **Start exploration**.
4. Na tej samej atrakcji oddaj **Yes** w jednej karcie i **No** w drugiej.
5. Jako organizator kliknij **End voting**. W **Voting Summary** pokaż wspólny wynik **`1 Yes · 1 No`**.

### 2. Kamila — czas wizyty i źródła

**Cel**

> Solver potrzebuje czasu zwiedzania i informacji, skąd on pochodzi. Dziś moduł bierze kartę Explorera, dopasowuje ją do wpisu i zwraca szacunek, ewentualny limit oraz źródło. Ręcznie przygotowane wpisy o Rzymie pozwalają sprawdzić tę logikę na konkretnych przykładach, w tym przy braku danych.
>
> Po świętach Explorer pobierze listę atrakcji dla wybranego miasta przez MCP. Dla kandydatów wyszukamy na żądanie informacje w publicznych przewodnikach i na stronach atrakcji, używając nazwy i miasta. Jeśli znajdziemy wiarygodną informację o czasie lub limicie wizyty, dołączymy ją z linkiem. W przeciwnym razie użyjemy jawnie oznaczonego szacunku według kategorii. Do zapisania w sesji wystarczą karty pokazane grupie wraz z użytym czasem i źródłem.
>
> Lista propozycji będzie mogła zmieniać się wraz z miastem i zainteresowaniami grupy. Lokalny JSON z Rzymem zostaje jako przykład do testów, a źródła dla kolejnych atrakcji będziemy wyszukiwać w momencie planowania.

```powershell
dotnet run --project ./backend/AlignRoute.Knowledge
```

Pokaż **Borghese Gallery** — **90 min** to szacunek do planu, a **120 min** to limit ze źródła. Przy **Piazza Navona** pokaż, jak moduł oznacza szacunek oparty na kategorii, gdy w bazie brakuje wpisu.

Żeby pokazać przepływ danych, wczytaj przykładową listę kart w formacie Explorera:

```powershell
dotnet run --project ./backend/AlignRoute.Knowledge -- --enrich Rome ./backend/AlignRoute.Knowledge/Data/rome-explorer-demo.json
```

Wynik zachowuje ID kart i dodaje m.in. `estimatedVisitMinutes`, `maxVisitMinutes` oraz `sourceUrl`. Po integracji ID pozwoli powiązać te dane z głosami na tę samą atrakcję.

### 3. Konrad — solver na jeden dzień

**Cel**

> Najpopularniejsze atrakcje mogą zająć cały dzień i zostawić jednego uczestnika bez żadnego miejsca, na które zagłosował „Tak”. Już dziś solver bierze głosy, czasy wizyt i budżet dnia. Wśród zestawów, które mieszczą się w limicie, najpierw maksymalizuje liczbę osób z przynajmniej jednym swoim „Tak”, a potem porównuje punkty grupy.
>
> Po integracji solver dostanie rzeczywiste głosy z sesji i czasy wizyt z modułu Knowledge. Rozbudujemy go o kolejne dni i czasy przejść między miejscami z MCP. Dzisiejsze scenariusze pozwolą sprawdzić, czy po tej rozbudowie nadal działa reguła chroniąca jedyne „Tak” uczestnika.

```powershell
dotnet run --project ./backend/AlignRoute.Planner/AlignRoute.Planner
```

Pokaż **235 z 250 minut** w pierwszym scenariuszu oraz **3 z 3 uczestników** w scenariuszu ochrony jedynego „Tak”. W tym prototypie budżet obejmuje czasy zwiedzania. Czasy przejść dojdą przy integracji.

### 4. Mateusz — ewaluacja wykonalności planu

**Cel**

> Gotowy harmonogram trzeba sprawdzić przed pokazaniem go grupie. Już dziś ewaluator sumuje czasy wizyt i przejść, uwzględnia przerwę i bufor w budżecie dnia, a przy przekroczeniu wskazuje konkretny dzień i liczbę minut. Przykładowe plany w testach dają nam znane wyniki do porównania.
>
> Po integracji tę samą kontrolę wykonamy na planie wygenerowanym dla rzeczywistej sesji. Jeśli dzień przekroczy budżet, Planista dostanie informację, który dzień trzeba poprawić i o ile minut.

```powershell
dotnet test ./backend/AlignRoute.Evaluation --logger "console;verbosity=detailed"
```

Pokaż test zwykłego planu i test przekroczenia budżetu. Drugi sprawdza, czy ewaluator wykrył **390 min** przekroczenia. **10 zaliczonych testów** oznacza, że ewaluator poprawnie obsłużył zarówno wykonalne, jak i niewykonalne plany.

### Co dziś działa i jak to połączymy

W aplikacji działa głosowanie i podsumowanie grupowe. Knowledge, solver i ewaluator wykonują już swoje obliczenia jako osobne moduły na danych demonstracyjnych. Przycisk **End voting** otwiera ekran wyników, a endpoint harmonogramu zwraca przykładową odpowiedź.

Po świętach Explorer pobierze miejsca dla wybranego miasta i uzupełni karty o czasy wizyt. Po głosowaniu Planista przekaże solverowi głosy, czasy wizyt i czasy przejść. Solver ułoży plan, a ewaluator sprawdzi budżet każdego dnia przed jego pokazaniem grupie.

## Uruchomienie lokalne

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Caddy](https://caddyserver.com/docs/install) — Windows `winget install CaddyServer.Caddy`, macOS `brew install caddy`
- Klucz API PSNC do generowania atrakcji przez Explorera. Dema terminalowe działają samodzielnie.

Jeśli klucz PSNC nie jest jeszcze skonfigurowany, zapisz go lokalnie przez User Secrets:

```powershell
dotnet user-secrets set "LlmSettings:ApiKey" "TWÓJ_KLUCZ_PSNC" --project ./backend/AlignRoute.Api
```

Możesz też ustawić zmienną środowiskową `LlmSettings__ApiKey` przed uruchomieniem backendu.

**Terminal 1 — backend**

```powershell
dotnet run --project ./backend/AlignRoute.Api --launch-profile http
```

Backend startuje na `http://localhost:5038` i automatycznie tworzy bazę `alignroute-dev.db`.

**Terminal 2 — Caddy**

```powershell
caddy run
```

Otwórz [http://localhost:8080](http://localhost:8080). Przed pokazem sprawdź [healthcheck](http://localhost:8080/api/health). Oczekiwana odpowiedź to `{"status":"healthy"}`.

## Jak działa aplikacja

- **Backend** — .NET 10 Minimal API, EF Core, SQLite i SignalR. Obsługuje sesje, głosy, wyniki grupowe i powiadomienia na żywo.
- **Explorer** — `POST /api/sessions/{id}/explore` generuje propozycje przez PSNC (`gpt-oss_120b`). `POST /api/sessions/{id}/generate-plan` zwraca przykładową odpowiedź planu.
- **Frontend** — HTML, CSS i JavaScript z Leaflet. Ekrany to Landing, Create, Join, Lobby, Voting i Results. W razie błędu eksploracji interfejs może pokazać przykładowe karty. Wspólne głosy i synchronizacja wymagają działającego API.
- **Caddy** — serwuje frontend na porcie `8080`, a żądania `/api/*` i `/hub*` przekazuje do backendu na porcie `5038`.

## Udostępnianie przez ngrok

Gdy backend i Caddy działają, uruchom jeden tunel:

```powershell
ngrok http 8080
```

## Dokumentacja

- [PLAN_ROZWOJU.md](PLAN_ROZWOJU.md) — podział zadań i kolejne etapy integracji.
- [CODE_AUDIT.md](CODE_AUDIT.md) — audyt kodu.
