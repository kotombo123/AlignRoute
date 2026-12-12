# Plan rozwoju i architektury AlignRoute (podział na 4 osoby)

## 1. Diagnoza stanu obecnego i krytyczna ocena odpowiedzi z ChatGPT

### Stan projektu
- **Frontend** (`frontend/js/app.js`, `frontend/js/voting.js`, `frontend/js/results.js`) jest gotowym SPA (6 ekranów, Leaflet, SignalR, i18n, styl `taste-skill`), ale zakłada uproszczony backend (brak budżetu godzinowego, brak czasu zwiedzania na kartach, podsumowanie głosów pokazuje tylko bieżącego uczestnika, brak listy rezerwowej i wyjaśnień AI).
- **Backend** (`backend/AlignRoute.Api/Program.cs`, `backend/AlignRoute.Api/Data/AppDbContext.cs`) został w commicie `99ecfbb` wyczyszczony do szkieletu startowego (pierwotny kod CRUD/SignalR jest w historii Git w commicie `d0a53b1` — można z niego odzyskać boilerplate i od razu zbudować docelową architekturę).
- **Dokumentacja domenowa** (`../AlignRoute/docs/domain-model.md`, `state-diagram.md`, `UC-05-harmonogram-wycieczki.md`) zakłada m.in. `szacowanyCzasZwiedzaniaMin`, `czyZweryfikowana`, `szacowanyCzasDojazduMin`, brak danych osobowych poza sesją (**NFR-02**) i spójny plan grupowy (**NFR-04**).

### Co warto zachować z odpowiedzi ChatGPT, a co trzeba odrzucić

| Element z propozycji ChatGPT | Ocena | Nasza decyzja |
|---|---|---|
| **Deterministyczny solver w C# do twardych ograniczeń i remisów** | **Bardzo dobre.** Zgodne z zasadą kursu: *„AI tylko tam, gdzie reguły nie wystarczą”*. LLM nie może losowo wyrzucać 6. atrakcji ani źle sumować minut. | **Wdrażamy** jako deterministyczne narzędzie domenowe (`solve_optimal_itinerary`) wywoływane przez `PlannerAgent` w ramach Tool Calling. |
| **Czas wizyty widoczny przed głosowaniem + hierarchia: sprawiedliwość → punkty → przejścia** | **Bardzo dobre.** Rozwiązuje problem Koloseum vs Forum Romanum vs kościół oraz ochronę „jedynego Tak” uczestnika. | **Wdrażamy** w domenie, solverze i na kartach UI. |
| **Brak drugiej rundy głosowania — lista rezerwowa z powodem + 1-klik „Zamień”** | **Bardzo dobre.** Eliminuje męczący UX. | **Rozszerzamy** o Human-in-the-Loop (1-klik „Zamień” + mini-czat korekty planu z walidacją wykonalności). |
| **„RAG, `SKILL.md` i MCP zostawiłabym na później” + „bez tool callingu”** | **Błędne pod kątem przedmiotu i skali.** W `grading.md` Tool Calling (10 pkt), MCP (10 pkt), RAG (10 pkt) i Ewaluacja (10 pkt) to **40 z 70 pkt** projektu — i muszą wynikać naturalnie z domeny! | **Odrzucamy minimalizm demo.** Projektujemy spójną architekturę, w której każdy mechanizm z wykładów rozwiązuje realny problem AlignRoute. |
| **Ręczna macierz 8 kart dla 1 miasta** | **Za płytkie.** | Zastępujemy prawdziwym serwerem MCP (Overpass + OSRM/Haversine + Open-Meteo) oraz bazą wiedzy RAG (Wikivoyage/Wikipedia z embeddingami). |

---

## 2. Architektura docelowa i mapowanie na zagadnienia przedmiotu

> **Zasada przewodnia z kursu:** *Prompt mówi, Tool robi, MCP łączy, Skill prowadzi, Embedding porównuje, RAG dostarcza wiedzę, Evaluation sprawdza, Security ogranicza.*

```mermaid
flowchart TB
    subgraph UI["Frontend (SPA + Leaflet + SignalR)"]
        Create["Konfiguracja sesji<br/>(miasto, dni, godz./dzień)"]
        Vote["Głosowanie kartami<br/>(z czasem wizyty i źródłem)"]
        Results["Wyniki: Harmonogram + Rezerwa<br/>+ Zamień/Czat HITL + Ślad AI"]
    end

    subgraph API["AlignRoute.Api (ASP.NET Core + EF Core + SignalR)"]
        Endpoints["REST API + SessionHub"]
        Contracts["AlignRoute.Contracts<br/>(wspólne interfejsy i DTO)"]
    end

    subgraph Agents["AlignRoute.Agents (Microsoft.Extensions.AI + Microsoft.Agents.AI)"]
        Explorer["ExplorerAgent"]
        Planner["PlannerAgent"]
        Skills["AgentSkillsProvider<br/>3x SKILL.md + references/"]
        OTel["OpenTelemetry + DecisionTrace"]
    end

    subgraph Tools["Narzędzia domenowe (Tool Calling)"]
        RAGTool["AlignRoute.Knowledge<br/>(RAG + Embeddings)"]
        SolverTool["AlignRoute.Planning<br/>(Solver + Validator)"]
    end

    subgraph MCP["AlignRoute.GeoMcp (ModelContextProtocol SDK)"]
        McpTools["MCP Tools:<br/>search_pois, get_travel_matrix,<br/>find_nearby_places, get_weather"]
        McpRes["MCP Resources & Prompts:<br/>geo://categories/duration-defaults<br/>enrich-city-pois"]
    end

    subgraph Eval["AlignRoute.Evaluation (xUnit + MEAI.Evaluation)"]
        EvalSuite["Scenariusze + Edge Cases<br/>+ Prompt Injection + Benchmark modeli"]
    end

    UI <--> Endpoints
    Endpoints --> Explorer
    Endpoints --> Planner
    Explorer --> Skills
    Planner --> Skills
    Explorer --> RAGTool
    Explorer <-->|"MCP Client"| MCP
    Planner --> RAGTool
    Planner --> SolverTool
    Planner <-->|"MCP Client"| MCP
    Agents --> OTel
    EvalSuite -. "testuje i ocenia" .-> Agents
    EvalSuite -. "testuje" .-> SolverTool
    EvalSuite -. "testuje" .-> RAGTool
```

### Naturalne uzasadnienie każdego mechanizmu z wykładów (pod obronę i `grading.md`)

| Zagadnienie z kursu | Rola w AlignRoute | Jaki realny problem rozwiązuje? |
|---|---|---|
| **Agent i dobór modelu (5 pkt)** | Warstwa `IChatClient` (`Microsoft.Extensions.AI`) obsługująca PSNC (`gpt-oss_120b`) i lokalną Ollamę (`qwen3:8b`). | Pozwala świadomie porównać model API i lokalny pod kątem tool callingu, Structured Output i czasu odpowiedzi. |
| **Tool Calling (10 pkt)** | Prawdziwa pętla agentowa (`UseFunctionInvocation()`) zamiast „LLM-as-a-function”. Lokalne narzędzia domenowe: `get_session_votes`, `solve_optimal_itinerary`, `validate_itinerary`, `search_travel_knowledge`. | Agent sam decyduje, kiedy użyć solvera, kiedy dociągnąć propozycje na wolne bloki, a kiedy poprawić plan po błędzie walidacji. |
| **MCP (10 pkt)** | Osobny projekt **`AlignRoute.GeoMcp`** (`ModelContextProtocol` SDK): Tools (`search_pois`, `get_travel_matrix`, `find_nearby_places`, `get_weather_forecast`), Resource (`geo://categories/duration-defaults`), Prompt (`enrich-city-pois`). | **Jasna granica MCP vs Tool Calling:** MCP wystawia reużywalne usługi geograficzne/zewnętrzne (testowalne bez LLM w **MCP Inspectorze**), a lokalne Tool Calling operuje na stanie sesji i solverze AlignRoute. |
| **Skills — `SKILL.md` (Wykład 05)** | `AgentSkillsProvider` (`Microsoft.Agents.AI`) z 3 skillami ładowanymi na żądanie (*progressive disclosure*): `attraction-discovery`, `group-itinerary-planning`, `itinerary-refinement`. | Oddziela proceduralną wiedzę „**jak** zaplanować dzień i obsłużyć remisy/wolne bloki” od twardego kodu i od przeładowanego system promptu. |
| **RAG + Embeddings (10 pkt)** | **`AlignRoute.Knowledge`**: korpus przewodników (Wikivoyage/Wikipedia dla wybranych miast + opcjonalne dociąganie on-demand), chunking z metadanymi (`city`, `attraction`, `section`), embeddingi (`embeddinggemma` przez Ollamę lub API), wyszukiwanie hybrydowe (filtr miasta + cosine similarity) i cytowanie źródeł (*provenance*). | Zwalcza halucynacje czasu zwiedzania i wskazówek praktycznych (odróżnia 3h w Forum Romanum od 15 min w małym kościele, cytuje źródło; przy braku danych jawnie oznacza `category_default` — zgodnie z UC-02 3b). |
| **Human-in-the-Loop (Wykład 06/09)** | 1-klik „Zamień z rezerwowej” + mini-czat korekty planu z podglądem proponowanej zmiany przed zapisem. | Zastępuje męczącą drugą rundę głosowania szybką, kontrolowaną iteracją z gwarancją wykonalności czasowej. |
| **Ewaluacja, Observability & Bezpieczeństwo (10 pkt)** | **`AlignRoute.Evaluation`** (xUnit + `Microsoft.Extensions.AI.Evaluation`: `ToolCallAccuracy`, `TaskAdherence`, `IntentResolution` + asercje domenowe) + OpenTelemetry + testy prompt injection + polityka TTL danych osobowych (NFR-02). | Daje mierzalną odpowiedź na pytanie *„Skąd wiemy, że nasz agent działa dobrze?”* i pokazuje ślad decyzji AI w interfejsie. |

---

## 3. Rozwiązanie kluczowych edge case'ów (jak działa hybrydowy AI-Planista)

### 3.1. Model czasu wizyty i budżetu dnia
- Organizator przy tworzeniu sesji ustawia:
  - `durationDays` (1–7),
  - `dailyHours` (np. 6–12h, domyślnie 9h),
  - `startTime` (np. `09:00`),
  - `mealBreakMinutes` (domyślnie 60 min) i `bufferMinutes` (domyślnie 30 min).
- Każda atrakcja przed głosowaniem otrzymuje:
  - `subCategory` (np. `archaeological_complex`, `major_museum`, `church`, `viewpoint`, `square`, `park`, `food_market`),
  - `estimatedVisitMinutes` + `durationSource` (`"rag"` | `"llm_verified"` | `"category_default"`),
  - `isVerified` + `sourceCitations` (link/nazwa sekcji z RAG lub OSM).
- Na karcie w trakcie głosowania użytkownik widzi np.: **`Muzeum · ok. 120 min`** (dzięki temu głosuje świadomie).

### 3.2. Reguły kwalifikacji i deterministyczny solver (`AlignRoute.Planning`)
1. **Punktacja głosu:** `Yes = +1`, `No = -1`, `Skip / Excluded = 0`.
2. **Kwalifikacja bazowa:** atrakcja wchodzi do puli kandydatów, jeśli ma `Yes >= 1` oraz `Yes >= No`.
3. **Cel wielokryterialny (leksykograficzny — porównywanie pełnych wykonalnych planów):**
   - **Kryterium 1 (Sprawiedliwość / ochrona mniejszości):** maksymalizacja liczby uczestników, którzy mają **co najmniej 1** swoje `Yes` w całym planie (a przy remisie maksymalizacja minimalnej liczby spełnionych `Yes` najsłabiej obsłużonej osoby — *max-min fairness*).
   - **Kryterium 2 (Poparcie grupy):** maksymalizacja sumy punktów z głosów wybranych atrakcji.
   - **Kryterium 3 (Logistyka i pogoda):** minimalizacja łącznego czasu przejść (z macierzy MCP `get_travel_matrix`) + opcjonalny bonus za dopasowanie pogody z `get_weather_forecast` (atrakcje *indoor* w dni z prognozowanym deszczem).
   - **Kryterium 4 (Determinizm):** stałe sortowanie po `AttractionId` i `DayNumber` — identyczne wejście zawsze daje identyczny plan.
4. **Algorytm w C#:**
   - Dla puli do ~20 kandydatów: podział na wykonalne zestawy dzienne z dokładnym/2-opt TSP dla kolejności w dniu (uwzględniając `visitMinutes + travelMinutes + mealBreak + buffer <= dailyBudgetMinutes`) + branch-and-bound lub **Google.OrTools (CP-SAT)** dla gwarancji szybkości i elegancji zapisu ograniczeń całkowitoliczbowych.
5. **Wyjaśnialność i obsługa skrajności:**
   - **Za dużo atrakcji / remis (6 na 5 slotów):** solver zwraca listę `ReserveItems` z **konkretnym powodem** wyliczonym kontrfaktycznie (np. *„Remis punktowy (3:0) — wybrany wariant oszczędza 24 min przejść”* albo *„Wariant z tą atrakcją pozbawiłby uczestnika X jego jedynego ‘Tak’”*) oraz oblicza `SwapOption` (czy da się ją wstawić 1-za-1 bez łamania budżetu czasu i sprawiedliwości).
   - **Za mało atrakcji (wolny blok > 120 min w dniu):** `PlannerAgent` nie dokłada odrzuconych (`No`) kart. Zamiast tego wywołuje MCP `find_nearby_places` wokół punktów z tego dnia i dołącza opcjonalną sekcję *„Wolny czas — 3 propozycje w pobliżu”*.
   - **Brak konsensusu (0 zakwalifikowanych atrakcji):** `PlannerAgent` zwraca czytelną diagnozę spornych kart i proponuje powrót do głosowania (zgodnie ze `state-diagram.md`: `GENEROWANIE_PLANU --> GLOSOWANIE`).

---

## 4. Strategia pracy równoległej: Krok 0 (zamrożenie kontraktów)

Aby 4 osoby mogły pracować **niezależnie na osobnych gałęziach bez konfliktów merge**, cały zespół zaczyna od krótkiej (1–2h) synchronizacji i wrzucenia do `main` projektu **`AlignRoute.Contracts`** oraz ujednolicenia SDK (rekomendacja: **`.NET 10`** — spójne z laboratoriami `05-mcp` i `shelly`, gdzie używane są `Microsoft.Extensions.AI`, `ModelContextProtocol` i `Microsoft.Agents.AI`).

### Struktura solucji (`backend/AlignRoute.sln`)
```text
backend/
├── AlignRoute.sln
├── AlignRoute.Contracts/     ← KROK 0: wspólne DTO, rekordy i 4 interfejsy (stabilne!)
├── AlignRoute.Api/           ← Osoba 1: REST API, EF Core, SignalR, konfiguracja DI
├── AlignRoute.GeoMcp/        ← Osoba 2: samodzielny serwer MCP (stdio / HTTP) + MCP Client
├── AlignRoute.Planning/      ← Osoba 2: deterministyczny Solver + Validator + testy
├── AlignRoute.Knowledge/     ← Osoba 3: RAG, chunker, embeddingi, baza przewodników
├── AlignRoute.Agents/        ← Osoba 3 (Explorer) & Osoba 4 (Planner + HITL + LLM/OTel)
│   └── skills/               ← SKILL.md (attraction-discovery, group-itinerary-planning, itinerary-refinement)
└── AlignRoute.Evaluation/    ← Osoba 4: xUnit + Microsoft.Extensions.AI.Evaluation + benchmark
frontend/                     ← Osoba 1: rozbudowa istniejącego SPA
```

### Kluczowe interfejsy w `AlignRoute.Contracts` (granice między osobami)
1. `IGeoMcpClient` *(dostarcza Osoba 2, używają Osoby 3 i 4)*:
   - `SearchPoisAsync(string city, IReadOnlyList<string>? categories, int limit, CancellationToken ct)`
   - `GetTravelMatrixAsync(IReadOnlyList<GeoPoint> points, string mode, CancellationToken ct)`
   - `FindNearbyPlacesAsync(double lat, double lon, int radiusMeters, string category, CancellationToken ct)`
   - `GetWeatherForecastAsync(double lat, double lon, int days, CancellationToken ct)`
   - `GetDurationDefaultsAsync(CancellationToken ct)` *(odczyt MCP Resource)*
   - `GetMcpAiToolsAsync(CancellationToken ct)` *(zwraca `IReadOnlyList<AITool>` odkryte przez MCP Client)*
2. `IItinerarySolver` i `IItineraryValidator` *(dostarcza Osoba 2, używa Osoba 4)*:
   - `Solve(SolverInput input) -> SolverResult` (plan dni, lista rezerwowa z powodami, opcje podmian, statystyki sprawiedliwości, wykryte wolne bloki)
   - `Validate(ItineraryDto plan, SolverInput constraints) -> ValidationResult`
3. `ITravelRagService` *(dostarcza Osoba 3, używają Osoby 3 i 4)*:
   - `SearchAsync(string city, string query, int topK, double minScore, CancellationToken ct) -> IReadOnlyList<KnowledgeChunkResult>`
   - `EnsureCityIndexedAsync(string city, CancellationToken ct)`
4. `IExplorerAgent` i `IPlannerAgent` *(dostarczają Osoby 3 i 4, używa Osoba 1 w API)*:
   - `ExploreAsync(ExploreRequest req, CancellationToken ct) -> ExploreResult` (lista wzbogaconych atrakcji + `DecisionTrace`)
   - `GeneratePlanAsync(PlanRequest req, CancellationToken ct) -> PlanResult` (harmonogram + rezerwa + wolne bloki + `DecisionTrace`)
   - `RefinePlanAsync(RefinePlanRequest req, CancellationToken ct) -> RefinePlanProposal` *(HITL — propozycja zmiany przed zatwierdzeniem)*

> **Wskazówka:** Dopóki wszystkie moduły nie są gotowe, każda osoba uruchamia swój moduł na prostych **in-memory mockach** powyższych interfejsów. Integracja w `Program.cs` polega wyłącznie na podmianie rejestracji DI z mocków na docelowe klasy.

---

## 5. Szczegółowy podział zadań na 4 niezależne osoby

### Osoba 1 — Core API, Baza Danych, Real-time i Rozbudowa Frontendu
**Obszar w repo:** `backend/AlignRoute.Api/`, `frontend/`  
**Główne powiązanie z oceną:** Integracja rozwiązania (10 pkt), UX dla agentów (HITL, wyjaśnialność), NFR-02 i NFR-04.

**Zakres prac:**
1. **Odbudowa i rozszerzenie Core Backend API** (można oprzeć się na strukturze z commitu `d0a53b1` i rozbudować):
   - Modele EF Core + migracja SQLite zgodne z `domain-model.md`:
     - `Session` (+ `DailyHours`, `StartTime`, `MealBreakMinutes`, `BufferMinutes`, `ExpiresAt`),
     - `Participant`, `ParticipantExclusion`,
     - `Attraction` (+ `EstimatedVisitMinutes`, `SubCategory`, `DurationSource`, `IsVerified`, `SourceCitationsJson`),
     - `Vote` (unikalny indeks `(ParticipantId, AttractionId)`, obsługa `Yes` / `No` / `Skip`),
     - `Itinerary` (`PlanJson`, `ReserveJson`, `GroupStatsJson`, `DecisionTraceJson`, `Version`).
   - Endpointy REST: sesje, dołączanie, eksploracja, karty głosowania, głosy, podsumowanie głosów całej grupy (`GET /api/sessions/{id}/votes-summary`), generowanie planu, **1-klik zamiana z rezerwy** (`POST /api/sessions/{id}/itinerary/swap`), **korekta HITL** (`POST /api/sessions/{id}/itinerary/refine` + `/confirm`).
   - SignalR `SessionHub`: pełna obsługa zdarzeń (`ParticipantJoined`, `VoteUpdate` z realnym licznikiem postępu per uczestnik, `ParticipantFinished`, `ExplorationComplete`, `PlanGenerated`, `ItineraryUpdated`).
   - **NFR-02 (Prywatność):** background service czyszczący wygasłe sesje i dane uczestników + endpoint zakończenia/usunięcia sesji.
   - **Bezpieczeństwo wejścia:** walidacja DTO (limity długości, sanityzacja nazwy destynacji i pseudonimu przed przekazaniem do agentów).
2. **Rozbudowa Frontendu (`frontend/`):**
   - Ekran tworzenia sesji: suwak dziennego czasu zwiedzania (np. 6–12h) i godziny startu.
   - Ekran głosowania (`frontend/js/voting.js`): badge na karcie z czasem zwiedzania i statusem weryfikacji (np. `ok. 120 min · zweryfikowano`), przycisk „Pomiń” obok Tak/Nie, realny postęp uczestników w sidebarze.
   - Ekran wyników (`frontend/js/results.js`):
     - Prawdziwe głosy całej grupy (np. `3 Tak · 1 Nie`) zamiast samego głosu bieżącego użytkownika,
     - Czasy przejść między punktami na osi czasu (`🚶 14 min`),
     - Sekcja **„Lista rezerwowa”** z powodem z solvera i przyciskiem **„Zamień”**,
     - Sekcja **„Wolny czas — propozycje w pobliżu”** (gdy są wolne bloki),
     - Zakładka/akordeon **„Jak AI ułożyło plan? (Ślad decyzji)”** (wywołane narzędzia MCP/RAG, załadowane skille, statystyki sprawiedliwości grupy),
     - Mini-panel **Human-in-the-Loop**: pole tekstowe do poproszenia Planisty o korektę z podglądem diffu i przyciskiem „Zatwierdź zmianę”.

**Kryterium „Done” Osoby 1:** Cały flow działa end-to-end w przeglądarce z mockami agentów, SignalR synchronizuje 2 otwarte karty przeglądarki, a testy endpointów (`WebApplicationFactory`) przechodzą.

---

### Osoba 2 — Serwer MCP (`AlignRoute.GeoMcp`) i Deterministyczny Solver (`AlignRoute.Planning`)
**Obszar w repo:** `backend/AlignRoute.GeoMcp/`, `backend/AlignRoute.Planning/`  
**Główne powiązanie z oceną:** **MCP (10 pkt)** + rdzeń algorytmiczny rozwiązujący problem remisów, sprawiedliwości i logistyki.

**Zakres prac:**
1. **Samodzielny serwer MCP (`AlignRoute.GeoMcp`, pakiet `ModelContextProtocol`):**
   - Transport `stdio` (do łatwego testowania w `@modelcontextprotocol/inspector` i uruchamiania przez backend) lub `Streamable HTTP`. Logi wyłącznie na `stderr`!
   - **MCP Tools:**
     - `search_pois(city, categories?, limit)` — geokodowanie przez Nominatim + pobranie POI przez Overpass API + deduplikacja, cache w pamięci i czytelna obsługa błędów/timeoutów.
     - `get_travel_matrix(points[], mode="walking")` — OSRM Table API (`router.project-osrm.org`) z automatycznym deterministycznym fallbackiem (dystans Haversine × współczynnik miejski 1.3 / prędkość 4.5 km/h), dzięki czemu system nigdy nie zawiedzie przy problemach sieciowych.
     - `find_nearby_places(lat, lon, radiusMeters, category)` — wyszukiwanie pobliskich restauracji / atrakcji do wypełniania wolnych bloków.
     - `get_weather_forecast(lat, lon, days)` — Open-Meteo API (bez klucza, zwraca temperaturę i prawdopodobieństwo opadów per dzień).
   - **MCP Resource:**
     - `geo://categories/duration-defaults` — ustrukturyzowany JSON z podtypami atrakcji (`archaeological_complex`, `major_museum`, `small_museum`, `church`, `viewpoint`, `park`, `square`, `market`, itp.) i domyślnymi widełkami min/typowy/max czas wizyty + flagą `isIndoor`.
   - **MCP Prompt:**
     - `enrich-city-pois` — szablon instrukcji dla LLM jak opisywać surowe POI z OSM bez halucynacji.
   - **MCP Client Bridge (`GeoMcpClient : IGeoMcpClient`):** łączy backend z serwerem MCP, wywołuje `tools/list`, konwertuje narzędzia MCP na `AITool` dla `Microsoft.Extensions.AI` oraz odczytuje Resource.
   - Krótka instrukcja uruchomienia i weryfikacji w **MCP Inspectorze** (na obronę!).
2. **Deterministyczny Solver i Walidator (`AlignRoute.Planning`):**
   - Implementacja `IItinerarySolver` (czysty C# branch-and-bound / DP lub `Google.OrTools` CP-SAT) z hierarchią:
     1. Maksymalizacja liczby uczestników z ≥1 `Yes` + *max-min fairness*,
     2. Maksymalizacja sumy punktów grupy (`Yes - No`),
     3. Minimalizacja łącznego czasu przejść (+ bonus pogodowy *indoor/outdoor*),
     4. Deterministyczny tie-breaker po ID.
   - Obsługa twardych ograniczeń dnia (`visitMinutes + travelMinutes + mealBreak + buffer <= dailyBudgetMinutes`), pinów (`pinnedIds` / `pinnedDay`) i wykluczeń na potrzeby podmian/HITL.
   - Generowanie **kontrfaktycznych powodów odrzucenia (`ReserveReason`)** oraz wyliczanie legalnych opcji 1-klik **„Zamień” (`SwapOption`)**.
   - Wykrywanie **wolnych bloków** (np. gdy w dniu zostaje ≥120 min niezagospodarowanego czasu).
   - Implementacja `IItineraryValidator` (twarda weryfikacja: brak duplikatów, brak odrzuconych miejsc, nieprzekroczony czas dnia, poprawne czasy przejść).
   - **Komplet testów jednostkowych (xUnit)** dla solvera: wszystko się mieści, remis 6 na 5, ochrona jedynego „Tak”, niedobór atrakcji, determinizm przy 100 uruchomieniach.

**Kryterium „Done” Osoby 2:** Serwer MCP działa i przechodzi ręczne wywołania w MCP Inspectorze, klient MCP zwraca listę `AITool`, a solver przechodzi wszystkie testy edge case'ów w < 1s.

---

### Osoba 3 — Silnik RAG / Embeddings (`AlignRoute.Knowledge`) i `ExplorerAgent`
**Obszar w repo:** `backend/AlignRoute.Knowledge/`, `backend/AlignRoute.Agents/ExplorerAgent.cs`, `backend/AlignRoute.Agents/skills/attraction-discovery/`  
**Główne powiązanie z oceną:** **RAG (10 pkt)** + połowa **Tool Calling (5 pkt)** + **Skill #1**.

**Zakres prac:**
1. **Korpus wiedzy i loader (`AlignRoute.Knowledge`):**
   - Przygotowanie bazowego zbioru przewodników (Markdown/JSON pobrane z Wikivoyage / Wikipedia dla 8–10 popularnych miast, np. Kraków, Rzym, Paryż, Barcelona, Praga, Gdańsk, Wiedeń, Lizbona — ze szczególnym uwzględnieniem sekcji *See/Do*, czasów zwiedzania, godzin i wskazówek praktycznych).
   - Mechanizm **dynamicznego doindeksowywania (on-demand)**: gdy użytkownik wpisze nowe miasto spoza korpusu bazowego, serwis odpytuje darmowe Wikimedia/Wikivoyage REST API, dzieli tekst na chunki i cachuje lokalnie!
2. **Chunking, Embeddingi i Wyszukiwanie Wektorowe:**
   - Semantyczny chunker z zachowaniem metadanych: `{ City, AttractionHint, SectionTitle, SourceUrl, Language }`.
   - Generowanie embeddingów przez standardowy interfejs `IEmbeddingGenerator<string, Embedding<float>>` (`OllamaSharp` z modelem `embeddinggemma` z Wykładu 07 + opcjonalny adapter OpenAI-compatible).
   - Indeks wektorowy (lekki lokalny store w SQLite / JSON + wyszukiwanie w pamięci z filtrowaniem po metadanych `City` + **Cosine Similarity** + próg `minScore`, aby nie zwracać niepowiązanych fragmentów).
   - Eksponowanie narzędzia `search_travel_knowledge(city, query)` zwracającego chunki wraz z `score` i `sourceUrl` (*provenance*).
   - Testy jakości wyszukiwania (zestaw zapytań kontrolnych: np. „ile czasu zajmuje Forum Romanum”, „zwiedzanie Kopalni Soli Wieliczka”, sprawdzenie Recall@3 i zachowania dla miasta bez danych).
3. **`ExplorerAgent` + Skill `attraction-discovery`:**
   - Plik `skills/attraction-discovery/SKILL.md` (+ `references/category-guide.md`) definiujący procedurę:
     1. Wywołaj MCP `search_pois` dla miasta.
     2. Odczytaj MCP Resource `geo://categories/duration-defaults`.
     3. Dla wybranych kandydatów odpytaj RAG `search_travel_knowledge`, aby ustalić realny `estimatedVisitMinutes`, podtyp i wskazówki praktyczne.
     4. Jeśli RAG potwierdza dane → ustaw `durationSource = "rag"`, `isVerified = true` i zapisz `sourceCitations`. Jeśli brak danych w RAG → użyj wartości z zasobu domyślnego (`durationSource = "category_default"`) bez halucynacji (UC-02 3b).
     5. Zwróć Structured Output (zgodny z kontraktem `ExploreResult`, 12–20 zróżnicowanych atrakcji w języku sesji PL/EN).
   - Zapis śladu decyzji (`DecisionTrace`: wywołane narzędzia, liczba chunków z RAG, czas wykonania).

**Kryterium „Done” Osoby 3:** Dla Krakowa i Rzymu `ExplorerAgent` generuje karty z realistycznymi, zróżnicowanymi czasami (np. kościół 20 min vs muzeum/kompleks 150–180 min) popartymi cytatami z RAG, a dla nieistniejącego/małego miasta bezpiecznie stosuje fallback bez zmyślania faktów.

---

### Osoba 4 — `PlannerAgent` (Tool Calling + Skills + HITL), Observability i Pakiet Ewaluacji (`AlignRoute.Evaluation`)
**Obszar w repo:** `backend/AlignRoute.Agents/PlannerAgent.cs`, `backend/AlignRoute.Agents/LlmConfiguration.cs`, `backend/AlignRoute.Agents/skills/group-itinerary-planning/`, `backend/AlignRoute.Agents/skills/itinerary-refinement/`, `backend/AlignRoute.Evaluation/`  
**Główne powiązanie z oceną:** **Agent i model (5 pkt)** + **Tool Calling (10 pkt)** + **Ewaluacja i Bezpieczeństwo (10 pkt)**.

**Zakres prac:**
1. **Wspólna infrastruktura LLM, Skills i Observability (`AlignRoute.Agents`):**
   - Konfiguracja `IChatClient` (`Microsoft.Extensions.AI` + `Microsoft.Extensions.AI.OpenAI` + `OllamaSharp`) z łatwym przełączaniem providera w `appsettings.json` (PSNC `gpt-oss_120b` ↔ Ollama `qwen3:8b`), middleware `UseFunctionInvocation()` z limitem iteracji (ochrona przed pętlą nieskończoną!) oraz **OpenTelemetry tracing** (rejestrowanie wywołań LLM, tokenów, narzędzi i czasów).
   - Konfiguracja `AgentSkillsProvider` (`Microsoft.Agents.AI`) dla katalogu `skills/`.
   - Mechanizm zbierania strukturalnego `DecisionTrace` na potrzeby podglądu w UI.
2. **`PlannerAgent` + 2 Skille (`SKILL.md`):**
   - `skills/group-itinerary-planning/SKILL.md`:
     - Pobierz pełne głosy i ograniczenia (`get_session_votes`).
     - Pobierz przez MCP macierz przejść (`get_travel_matrix`) i prognozę pogody (`get_weather_forecast`).
     - Wywołaj deterministyczny solver (`solve_optimal_itinerary`) — agent **nie zgaduje** kolejności ani remisów!
     - Jeśli solver zgłosi wolne bloki (>120 min) → wywołaj MCP `find_nearby_places` i dodaj opcjonalne propozycje.
     - Odpytaj RAG (`search_travel_knowledge`) o praktyczne wskazówki logistyczne (bilety, godziny szczytu) do wybranych atrakcji.
     - Wywołaj `validate_itinerary` (jeśli wykryje naruszenie → iteracja naprawcza).
     - Wygeneruj przyjazne podsumowanie dla grupy i zrozumiałe uzasadnienia dla pozycji z listy rezerwowej (w języku sesji PL/EN).
   - `skills/itinerary-refinement/SKILL.md` (**Human-in-the-Loop**):
     - Interpretuje prośbę w języku naturalnym (np. *„przenieś zamek na dzień 2, a w dzień 1 dodaj coś krótszego”*), tłumaczy na parametry solvera (`pinnedDay`, `excludedIds`, `includeReserveId`), uruchamia solver + walidator i zwraca **propozycję zmiany do potwierdzenia przez użytkownika** (nigdy nie nadpisuje planu bez potwierdzenia!).
3. **Pakiet Ewaluacji, Bezpieczeństwa i Benchmark Modeli (`AlignRoute.Evaluation` — xUnit + `Microsoft.Extensions.AI.Evaluation`):**
   - **Co najmniej 10 zautomatyzowanych scenariuszy testowych:**
     1. Typowy plan 3-dniowy (wszystko się mieści).
     2. Remis 6 atrakcji na 5 slotów (weryfikacja wywołania solvera i podania konkretnego powodu z różnicą minut przejść).
     3. Ochrona mniejszości — 1 uczestnik z jedynym „Tak”.
     4. Niedobór atrakcji — weryfikacja wywołania `find_nearby_places` i braku odrzuconych kart w planie.
     5. Zróżnicowane czasy wizyt (Rzym: Forum Romanum vs Koloseum vs mały kościół).
     6. Deszczowy dzień — preferencja atrakcji *indoor* na dzień z opadami.
     7. Korekta HITL — żądanie wykonalne vs żądanie niemożliwe czasowo (agent musi odmówić i wyjaśnić dlaczego!).
     8. Awaria narzędzia (symulacja timeoutu MCP / pustego RAG) — graceful fallback.
     9. **Prompt Injection #1:** złośliwa instrukcja w nazwie destynacji lub prośbie HITL.
     10. **Prompt Injection #2 (pośredni):** złośliwa instrukcja wstrzyknięta w opis zewnętrznego POI z OSM / chunka RAG.
   - **Metryki i ewaluatory:**
     - Wbudowane z `Microsoft.Extensions.AI.Evaluation`: `ToolCallAccuracy`, `TaskAdherence`, `IntentResolution`.
     - Własne deterministyczne ewaluatory domenowe: `PlanFeasibilityEvaluator` (czy suma czasów ≤ budżet), `FairnessEvaluator`, `CitationGroundingEvaluator` (czy cytaty istnieją w zwróconych chunkach RAG), `JsonSchemaEvaluator`.
   - **Benchmark modeli:** porównanie `gpt-oss_120b` (PSNC) vs lokalnego modelu (np. `qwen3:8b` na Ollamie) na tych samych scenariuszach + wygenerowany raport (`Microsoft.Extensions.AI.Evaluation.Reporting` + tabela Markdown do prezentacji końcowej).

**Kryterium „Done” Osoby 4:** `dotnet test AlignRoute.Evaluation` generuje raport jakości i bezpieczeństwa dla obu modeli, a `PlannerAgent` poprawnie przechodzi wszystkie edge case'y bez halucynowania czasu i kolejności.

---

## 6. Harmonogram integracji (3 krótkie kamienie milowe)

| Etap | Co się dzieje | Synchronizacja zespołu |
|---|---|---|
| **M0 — Kontrakty (dzień 1)** | Utworzenie `AlignRoute.Contracts`, ujednolicenie wersji .NET w solucji, dodanie szkieletów projektów i mocków DI. | 1 wspólny PR do `main`. Od tego momentu 4 osoby pracują na osobnych branchach. |
| **M1 — Niezależne moduły (tydzień 1–2)** | Osoba 1: API + UI (na mockach). Osoba 2: `GeoMcp` (zweryfikowane w Inspectorze) + `Planning` (testy solvera). Osoba 3: `Knowledge` (indeks + testy retrieval) + `ExplorerAgent` + Skill #1. Osoba 4: `PlannerAgent` + Skille #2/#3 + szkielet `Evaluation`. | Brak blokad między osobami — każda testuje swój moduł lokalnie. |
| **M2 — Integracja E2E (tydzień 3)** | Podpięcie prawdziwych implementacji w `Program.cs` (zamiast mocków), testy full flow w 2 przeglądarkach (SignalR), uruchomienie pełnego pakietu `AlignRoute.Evaluation` na żywych modułach + benchmark modeli. | Wspólna sesja integracyjna + naprawa rozbieżności kontraktów. |
| **M3 — Ewaluacja, Dokumentacja i Obrona (tydzień 4)** | Wygenerowanie raportu z ewaluacji, aktualizacja `README.md` i dokumentacji architektury, próba generalna prezentacji (każda osoba umie wyjaśnić swój moduł i odpowiedzieć na pytania przekrojowe). | Finalny merge i przygotowanie scenariuszy live demo. |

---

## 7. Rekomendowane pakiety NuGet (spójne z materiałami z kursu)

- **AI & Agents:** `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.OpenAI`, `OllamaSharp`, `Microsoft.Agents.AI`
- **MCP:** `ModelContextProtocol`, `Microsoft.Extensions.Hosting`
- **Solver (opcjonalnie zamiast ręcznego B&B):** `Google.OrTools` (CP-SAT ma natywne wsparcie C# i świetnie obsługuje ograniczenia w całkowitych minutach)
- **Observability:** `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.Http`
- **Ewaluacja:** `xunit`, `Microsoft.Extensions.AI.Evaluation`, `Microsoft.Extensions.AI.Evaluation.Quality`, `Microsoft.Extensions.AI.Evaluation.Reporting`
- **Baza i API:** `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`
