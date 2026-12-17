# Plan rozwoju i architektury AlignRoute (podział na 4 osoby)

> **Wersja zaktualizowana pod aktualny stan `main` (po commitach z `Caddyfile`, `ExplorerAgent`, `SessionEndpoints`, `CODE_AUDIT.md` i poprawkach `results.js` / `map.js`).**

---

## Plan na teraz

AlignRoute pomaga grupie wybrać atrakcje i ułożyć wycieczkę dzień po dniu. Dziś aplikacja zbiera głosy, ekran wyników pokazuje głosy bieżącego użytkownika, a przycisk generowania planu zwraca stały komunikat. Docelowo Explorer dostarczy atrakcje ze współrzędnymi i szacowanym czasem wizyty, a Planista wywoła solver, który ułoży plan z głosów grupy, uwzględniając czas wizyt i przejść.

Pracujemy w `AlignRoute_dev`, każdy na swojej gałęzi. Do jutrzejszego pokazu używamy na `.NET 10`. Każdy udostępnia link do swojej gałęzi i krótki opis uruchomienia. W tym podziale krok M0 z harmonogramu integracji przypada na początek etapu 2.

| Osoba | Kto |
|---|---|
| **1 — API i frontend** | Ziemek |
| **2 — MCP i solver** | Konrad |
| **3 — RAG i Explorer** | Kamila |
| **4 — Planista i ewaluacja** | Mateusz |

### Etap 1 — do piątku 18.12.2026, przed świętami

**Na jutro pokazujemy dwie rzeczy.** W aplikacji dwie osoby głosują w jednej sesji i na ekranie wyników widać wspólne `1 Tak · 1 Nie`. Osobno uruchamiamy prototyp, który z przykładowych głosów i czasów wizyt wybiera atrakcje mieszczące się w jednym dniu.

| Osoba | Zadanie do jutra | Co można pokazać |
|---|---|---|
| **1 — API i frontend** | Naprawić zapis `Vote.SessionId`, dodać `GET /api/sessions/{id}/votes-summary` i wyświetlić liczniki `Tak/Nie` w `results.js`. | Dwa głosy oddane z dwóch kart przeglądarki dają wynik widoczny dla całej grupy. |
| **2 — MCP i solver** | Napisać mały solver C# dla jednego dnia. Z kilku atrakcji z głosami i czasami wizyt wybiera zestaw w zadanym limicie minut. Najpierw porównuje, ilu uczestników dostanie przynajmniej jedno swoje „Tak”, potem punkty grupy. | Uruchomienie na kilku atrakcjach pokazuje listę wybranych miejsc i łączny czas. |
| **3 — RAG i Explorer** | Przygotować kilka krótkich wpisów o atrakcjach w Rzymie i prostą funkcję C# wyszukującą je po nazwie. Każdy wpis ma link do źródła. Czas wizyty wpisujemy, jeśli wynika ze źródła. | Zapytanie o atrakcję zwraca fragment i źródło. Dla nieznanej atrakcji funkcja zwraca brak wyniku. |
| **4 — Planista i ewaluacja** | Napisać pierwszą automatyczną ocenę wykonalności planu na dwóch własnych przykładach JSON w formacie `plan` z `results.js`. Sprawdzić budżet dnia na podstawie czasów wizyt i przejść. | Poprawny plan przechodzi, a przekroczenie limitu daje wynik `FAIL` z liczbą minut przekroczenia. |

### Etap 2 — po świętach, pierwszy plan od głosowania do ekranu wyników

Na początku Osoba 1 wystawia jeden PR ze wspólnymi DTO i interfejsami z M0. Ustalenia robimy w komentarzach do PR-a. Potem każdy rozwija swoją docelową implementację na własnej gałęzi.

Osoba 1 może użyć mocków do sprawdzenia nowych widoków, zanim odpowiednie moduły będą gotowe. Na przykład tymczasowa odpowiedź Planisty z przykładowym planem pozwala sprawdzić, czy ekran poprawnie pokazuje kolejne dni i czasy wizyt. Dotychczasowy ekran odkrywania atrakcji dalej korzysta z prawdziwego połączenia z PSNC. Pod koniec etapu podpinamy docelowego Explorera i Planistę i sprawdzamy cały przepływ od odkrywania atrakcji przez głosowanie po gotowy plan.

| Osoba | Zadanie |
|---|---|
| **1 — API i frontend** | Podpiąć Explorer i Planistę do istniejących endpointów, zapisywać i odczytywać aktualny plan oraz pokazać czasy wizyt na kartach i plan według dni w wynikach. |
| **2 — MCP i solver** | Uruchomić `search_pois` w MCP i dostarczyć macierz czasów przejść z awaryjnym oszacowaniem. Rozwinąć solver do kilku dni i sprawdzać wykonalność planu. |
| **3 — RAG i Explorer** | Dodać embeddingi i wyszukiwanie z cytowaniem dla Rzymu. Wyposażyć Explorera w dane o miejscach z MCP i wyszukiwanie wiedzy o atrakcjach. Przy braku źródła oznaczać czas jako szacunek. |
| **4 — Planista i ewaluacja** | Uruchomić `IChatClient` i faktyczny Tool Calling. Planista przekazuje głosy i czasy do solvera, uruchamia walidację i zwraca plan w formacie obsługiwanym przez frontend. |

**Gotowe**, gdy dwie osoby w jednej sesji mogą zagłosować i dostać ten sam plan na kilka dni, wygenerowany z ich głosów.

### Etap 3 — po świętach, przypadki brzegowe i przygotowanie demo

| Osoba | Zadanie |
|---|---|
| **1 — API i frontend** | Pokazać listę rezerwową i powody wyboru. Dodać w UI zamianę atrakcji oraz podgląd i zatwierdzenie korekty. Sprawdzić synchronizację w dwóch kartach przez Caddy. |
| **2 — MCP i solver** | Obsłużyć remisy, legalne zamiany i wolne bloki. Dodać pobliskie propozycje oraz pogodę z MCP. Sprawdzić ochronę jedynego „Tak” i przestrzeganie limitu dnia. |
| **3 — RAG i Explorer** | Dopracować skill `attraction-discovery`, sprawdzić trafność wyszukiwania dla drugiego miasta i zachowanie przy braku danych. Zweryfikować, czy odpowiedzi wskazują właściwe źródła. |
| **4 — Planista i ewaluacja** | Dodać skille Planisty, propozycję korekty do zatwierdzenia i ślad wywołań narzędzi. Rozszerzyć ewaluację o remisy, awarie i korekty. Porównać PSNC i Ollamę na tych samych scenariuszach. |

**Gotowe**, gdy na próbie demo umiemy pokazać zwykły plan, uzasadniony wybór przy remisie i zatwierdzoną korektę. Każda osoba dopisuje do dokumentacji sposób uruchomienia i pokazania swojego modułu.

---

## 1. Diagnoza aktualnego stanu kodu i krytyczna ocena propozycji ChatGPT

### Co już działa w repozytorium (`main`)
- **Brama Caddy (`Caddyfile`):** serwuje `frontend/` pod `http://localhost:8080` i proxuje `/api/*` oraz `/hub*` na backend `.NET` (`localhost:5038`). Frontend (`frontend/js/api.js`, `frontend/js/signalr-client.js`) korzysta już ze względnych ścieżek `/api` i `/hub`.
- **Działający fundament Backend API (`backend/AlignRoute.Api/`, obecnie `net9.0`, EF Core + SQLite):**
  - `Models/Entities.cs`: encje `Session`, `Participant`, `Attraction`, `Vote`, `Itinerary` (z kluczami **`int Id`**).
  - `Data/AppDbContext.cs`: skonfigurowane wszystkie 5 `DbSet`ów (`Database.EnsureCreated()`).
  - `Endpoints/SessionEndpoints.cs`: tworzenie sesji, pobieranie po kodzie, dołączanie z broadcastem `ParticipantJoined`, głosowanie (`POST /vote` + `VoteUpdate`), `PUT .../done` (`ParticipantFinished`), `GET /itinerary` oraz mockowe `POST /generate-plan`.
  - `Endpoints/ExplorationEndpoints.cs`: `POST /api/sessions/{id}/explore` i `GET /api/sessions/{id}/attractions` z broadcastem `ExplorationComplete`.
  - `Services/ExplorerAgent.cs`: działająca pierwsza wersja AI-Eksploratora wywołująca bezpośrednio PSNC (`gpt-oss_120b`) przez surowy `HttpClient` z ręczną 2-krokową korektą liczby kart (`[TOOL_RESULT: adjust_attractions_list]` jako wiadomość `user`).
- **Frontend (`frontend/`):** działające SPA z 6 ekranami, poprawionym parsowaniem `planJson` w `frontend/js/results.js` i reinicjalizacją mapy Leaflet w `frontend/js/map.js`.
- **Audyt kodu (`CODE_AUDIT.md`):** zinwentaryzowano już martwy kod i realne bugi do naprawy przy okazji rozbudowy.

### Zidentyfikowane luki i bugi do rozwiązania w nowej architekturze (w tym z `CODE_AUDIT.md`)
1. **Brak prawdziwego AI-Planisty:** `POST /api/sessions/{id}/generate-plan` w `SessionEndpoints.cs` zapisuje statyczny mock string JSON, a przy ponownym wywołaniu dokleja kolejny wiersz `Itinerary` (podczas gdy `GET /itinerary` zwraca `FirstOrDefaultAsync`, czyli zawsze najstarszy wpis).
2. **Brak współrzędnych i czasów zwiedzania w `ExplorerAgent.cs`:** model generuje tylko `Name`, `Description`, `Category`. Pola `Latitude`, `Longitude`, `ImageUrl` są zawsze `null` (mapa nie dostaje punktów, nie da się policzyć czasów przejść), a brak `EstimatedVisitMinutes` uniemożliwia układanie realistycznego harmonogramu dnia.
3. **Brak prawdziwego Tool Callingu, MCP, RAG, Skills i Ewaluacji:** obecny `ExplorerAgent.cs` symuluje wynik narzędzia tekstem w wiadomości `user` (nie używa `Microsoft.Extensions.AI` ani function calling). Tymczasem w `grading.md` **Tool Calling (10 pkt) + MCP (10 pkt) + RAG (10 pkt) + Ewaluacja (10 pkt) to 40/70 punktów projektu**.
4. **Konkretne bugi w `SessionEndpoints.cs` / konfiguracji:**
   - Brak endpointu `PUT /api/sessions/{sessionId}/participants/{participantId}/exclusions` (frontend wywołuje go w `voting.js:361` i dostaje `404`).
   - `Vote.SessionId` nie jest przypisywane przy zapisie głosu (`SessionEndpoints.cs:122` → zawsze `0` w SQLite).
   - `SessionSettings` z `appsettings.json` nie jest w ogóle podpięte ani walidowane.
   - Niespójność `LlmSettings:BaseUrl` (`appsettings.json` ma `https://llm.hpc.psnc.pl`, a `appsettings.Development.json` ma `https://llm.hpc.psnc.pl/v1`, co psuje doklejane `/chat/completions` poza trybem Dev).
   - Brak endpointu z zagregowanymi głosami całej grupy (`results.js` pokazuje tylko głosy lokalnego użytkownika z pamięci JS).
   - W `signalr-client.js` warto jawnie rzutować `String(sessionId)` przy wywołaniu `JoinSessionGroup(string sessionId)`, bo backend zwraca `sessionId` jako `int`.

### Co bierzemy z dyskusji z ChatGPT, a co odrzucamy

| Element z propozycji ChatGPT | Ocena | Nasza decyzja |
|---|---|---|
| **Deterministyczny solver w C# do twardych ograniczeń i remisów** | **Bardzo dobre.** Zgodne z zasadą kursu: *„AI tylko tam, gdzie reguły nie wystarczą”*. LLM nie może losowo wyrzucać 6. atrakcji ani źle sumować minut. | **Wdrażamy** jako deterministyczne narzędzie domenowe (`solve_optimal_itinerary`) wywoływane przez `PlannerAgent` przez Tool Calling. |
| **Czas wizyty przed głosowaniem + hierarchia: sprawiedliwość → punkty → przejścia** | **Bardzo dobre.** Rozwiązuje problem Koloseum vs Forum Romanum vs kościół oraz ochronę „jedynego Tak”. | **Wdrażamy** w encjach (`Entities.cs`), solverze i na kartach w `voting.js`. |
| **Brak drugiej rundy głosowania — lista rezerwowa z powodem + 1-klik „Zamień”** | **Bardzo dobre.** | **Rozszerzamy** o Human-in-the-Loop (1-klik „Zamień” + mini-czat korekty planu z podglądem przed zatwierdzeniem). |
| **„RAG, `SKILL.md` i MCP zostawić na później” + „bez tool callingu”** | **Błędne pod kątem wymagań przedmiotu (`grading.md`).** | **Odrzucamy.** Wpinamy MCP, RAG, Skills i Tool Calling tak, aby każde z nich rozwiązywało realny problem AlignRoute (współrzędne i przejścia, realne czasy wizyt, procedury edge case'ów). |
| **Ręczna macierz 8 kart dla 1 miasta** | **Za płytkie.** | Zastępujemy serwerem MCP (Overpass + OSRM/Haversine + Open-Meteo) i RAG (przewodniki Wikivoyage/Wikipedia + embeddingi). |

---

## 2. Architektura docelowa i pokrycie zagadnień kursu

> **Zasada przewodnia z kursu:** *Prompt mówi, Tool robi, MCP łączy, Skill prowadzi, Embedding porównuje, RAG dostarcza wiedzę, Evaluation sprawdza, Security ogranicza.*

```mermaid
flowchart TB
    subgraph Gateway["Caddyfile (:8080)"]
        UI["Frontend SPA<br/>(Create / Lobby / Voting / Results + HITL + Ślad AI)"]
    end

    subgraph API["AlignRoute.Api (:5038 — ASP.NET Core + EF Core + SignalR)"]
        Endpoints["SessionEndpoints + ExplorationEndpoints<br/>+ Itinerary/HITL Endpoints"]
        Contracts["AlignRoute.Contracts<br/>(wspólne DTO z int ID i 4 interfejsy)"]
    end

    subgraph Agents["AlignRoute.Agents (Microsoft.Extensions.AI + Microsoft.Agents.AI)"]
        Explorer["ExplorerAgent<br/>(ewolucja obecnego Services/ExplorerAgent.cs)"]
        Planner["PlannerAgent<br/>(zastępuje mock w generate-plan)"]
        Skills["AgentSkillsProvider<br/>3x SKILL.md + references/"]
        OTel["OpenTelemetry + DecisionTrace"]
    end

    subgraph Tools["Lokalne narzędzia domenowe (Tool Calling)"]
        RAGTool["AlignRoute.Knowledge<br/>(RAG + Embeddings)"]
        SolverTool["AlignRoute.Planning<br/>(Solver + Validator)"]
    end

    subgraph MCP["AlignRoute.GeoMcp (ModelContextProtocol SDK)"]
        McpTools["MCP Tools:<br/>search_pois, get_travel_matrix,<br/>find_nearby_places, get_weather"]
        McpRes["MCP Resources & Prompts:<br/>geo://categories/duration-defaults<br/>enrich-city-pois"]
    end

    subgraph Eval["AlignRoute.Evaluation (xUnit + MEAI.Evaluation)"]
        EvalSuite["Edge Cases + Prompt Injection<br/>+ Benchmark modeli (PSNC vs Ollama)"]
    end

    UI <-->|"/api/* + /hub*"| Endpoints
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

### Mapowanie mechanizmów z wykładów na wymagania `grading.md`

| Zagadnienie z kursu | Rola w AlignRoute | Jaki konkretny problem obecnego kodu rozwiązuje? |
|---|---|---|
| **Agent i dobór modelu (5 pkt)** | Warstwa `IChatClient` (`Microsoft.Extensions.AI`) obsługująca PSNC (`gpt-oss_120b`) i lokalną Ollamę (`qwen3:8b`). | Zastępuje surowy `HttpClient` z `ExplorerAgent.cs` i ujednolica konfigurację `LlmSettings:BaseUrl`. |
| **Tool Calling (10 pkt)** | Prawdziwa pętla agentowa (`UseFunctionInvocation()`) z lokalnymi narzędziami domenowymi: `get_session_votes`, `solve_optimal_itinerary`, `validate_itinerary`, `search_travel_knowledge`. | Zastępuje ręczny string `[TOOL_RESULT: ...]` prawdziwym Tool Calling i daje `PlannerAgent` narzędzia do układania, walidacji i korekty planu. |
| **MCP (10 pkt)** | Osobny projekt **`AlignRoute.GeoMcp`** (`ModelContextProtocol` SDK): Tools (`search_pois`, `get_travel_matrix`, `find_nearby_places`, `get_weather_forecast`), Resource (`geo://categories/duration-defaults`), Prompt (`enrich-city-pois`). | **Naprawia `Latitude/Longitude = null` z `CODE_AUDIT.md`** przez prawdziwe POI z OSM, dostarcza czasy przejść i pogodę. Jasna granica: MCP = usługi zewnętrzne (testowalne w MCP Inspectorze), Tool Calling = domena sesji i solver. |
| **Skills — `SKILL.md` (Wykład 05)** | `AgentSkillsProvider` (`Microsoft.Agents.AI`) z 3 skillami ładowanymi na żądanie: `attraction-discovery`, `group-itinerary-planning`, `itinerary-refinement`. | Rozdziela procedury agentów i obsługę edge case'ów od sztywnego kodu i długich system promptów. |
| **RAG + Embeddings (10 pkt)** | **`AlignRoute.Knowledge`**: przewodniki Wikivoyage/Wikipedia (korpus bazowy + dociąganie on-demand), chunking z metadanymi (`city`, `attraction`, `section`), embeddingi (`embeddinggemma`), cosine similarity + cytowanie źródeł (*provenance*). | Dostarcza realne czasy zwiedzania (`visitMinutes`: Forum Romanum 180 min vs kościół 15 min) i wskazówki praktyczne z potwierdzeniem źródła (UC-02 3b). |
| **Human-in-the-Loop (Wykład 06/09)** | 1-klik „Zamień z rezerwowej” + mini-czat korekty planu z propozycją zmiany przed zapisem. | Zastępuje drugą rundę głosowania szybką, bezpieczną korektą planu. |
| **Ewaluacja, Observability & Bezpieczeństwo (10 pkt)** | **`AlignRoute.Evaluation`** (xUnit + `Microsoft.Extensions.AI.Evaluation`: `ToolCallAccuracy`, `TaskAdherence`, `IntentResolution` + ewaluatory domenowe) + OpenTelemetry + testy prompt injection + TTL sesji (NFR-02). | Odpowiada na pytanie *„Skąd wiemy, że nasz agent działa dobrze?”* i dostarcza benchmark PSNC vs Ollama. |

---

## 3. Reguły AI-Planisty i obsługa edge case'ów

### 3.1. Czas wizyty i budżet dnia
- `Session` dostaje parametry konfigurowalne przy tworzeniu sesji: `DailyHours` (domyślnie `9`), `StartTime` (domyślnie `"09:00"`), `MealBreakMinutes` (`60`), `BufferMinutes` (`30`).
- `Attraction` dostaje: `EstimatedVisitMinutes` (int), `SubCategory` (np. `archaeological_complex`, `major_museum`, `church`, `viewpoint`, `park`, `square`), `DurationSource` (`"rag"` | `"llm_verified"` | `"category_default"`), `IsVerified` (bool), `SourceCitationsJson`.
- Na karcie głosowania (`voting.js`) użytkownik widzi np. **`Muzeum · ok. 120 min`**.

### 3.2. Deterministyczny solver (`AlignRoute.Planning`) i wyjaśnialność
1. **Punktacja głosu:** `Yes = +1`, `No = -1`, `Skip / wykluczenie kategorii = 0`.
2. **Kwalifikacja:** kandydatem do planu jest atrakcja z `Yes >= 1` oraz `Yes >= No`.
3. **Cel leksykograficzny (porównywanie pełnych wykonalnych planów):**
   1. **Sprawiedliwość (ochrona mniejszości):** maksymalizacja liczby uczestników z **≥ 1 swoim „Tak”** w całym wyjeździe, a dalej *max-min fairness* (podnoszenie wyniku najsłabiej obsłużonej osoby).
   2. **Poparcie grupy:** maksymalizacja sumy punktów (`Yes - No`) wybranych atrakcji.
   3. **Logistyka i pogoda:** minimalizacja łącznego czasu przejść (z MCP `get_travel_matrix`) + bonus pogodowy (atrakcje *indoor* w dni z prognozowanym deszczem z `get_weather_forecast`).
   4. **Deterministyczny tie-breaker:** stała kolejność `AttractionId` i `DayNumber` — zero losowości przy remisach.
4. **Obsługa skrajnych sytuacji:**
   - **Za dużo atrakcji / remis (6 na 5 slotów):** solver zwraca `ReserveItems` z **konkretnym powodem kontrfaktycznym** (np. *„Remis punktowy (3:0) — wybrany wariant oszczędza 24 min przejść”* lub *„Wariant z tą atrakcją zabrałby uczestnikowi X jedyne ‘Tak’”*) oraz legalną opcję 1-klik **„Zamień” (`SwapOption`)**.
   - **Za mało atrakcji (wolny blok ≥ 120 min w dniu):** `PlannerAgent` nie dokłada odrzuconych (`No`) kart; zamiast tego wywołuje MCP `find_nearby_places` i dokleja sekcję *„Wolny czas — 3 propozycje w pobliżu”*.
   - **Brak konsensusu (0 zakwalifikowanych atrakcji):** powrót do stanu `Voting` z diagnozą spornych kart (zgodnie ze `state-diagram.md`).
5. **Kompatybilność z `frontend/js/results.js`:** `PlanJson` zachowuje istniejącą strukturę `plan: [{ day, date, attractions: [{ id, name, suggestedTime, durationMinutes, travelMinutesFromPrevious, notes, lat, lon }] }]` (już wspieraną po commicie `60dd190`), rozszerzoną o pola `reserve`, `freeBlocks`, `groupStats` i `decisionTrace`.

---

## 4. Krok 0: Kontrakty pod równoległą pracę 4 osób

W aktualnym repo backend jest już działającą aplikacją (`AlignRoute.Api`). Aby 4 osoby mogły pracować **niezależnie bez konfliktów merge**, wykonujemy jeden krótki PR synchronizacyjny (**Krok 0**):
1. Decyzja o wersji SDK w solucji (rekomendacja: podbicie `TargetFramework` z `net9.0` na **`net10.0`**, żeby używać dokładnie tych samych wersji pakietów `Microsoft.Extensions.AI`, `ModelContextProtocol` i `Microsoft.Agents.AI`, co na laboratoriach `05-mcp` i `shelly`).
2. Dodanie projektu **`AlignRoute.Contracts`** z DTO opartymi o **`int` ID** (spójnie z obecnym `Models/Entities.cs`!) oraz 4 interfejsami granicznymi.
3. Dodanie pustych szkieletów pozostałych projektów do `backend/AlignRoute.sln`.

### Docelowa struktura solucji (`backend/AlignRoute.sln`)
```text
Caddyfile                     ← Osoba 1 (dodać health_uri /api/health)
frontend/                     ← Osoba 1 (rozbudowa SPA + porządki z CODE_AUDIT.md)
backend/
├── AlignRoute.sln
├── AlignRoute.Contracts/     ← KROK 0: wspólne DTO (int ID!) i 4 interfejsy
├── AlignRoute.Api/           ← Osoba 1: rozbudowa istniejących Endpoints, Entities, Hub + fixy z CODE_AUDIT.md
├── AlignRoute.GeoMcp/        ← Osoba 2: samodzielny serwer MCP + GeoMcpClient
├── AlignRoute.Planning/      ← Osoba 2: deterministyczny Solver + Validator + testy xUnit
├── AlignRoute.Knowledge/     ← Osoba 3: RAG, chunker, embeddingi, baza przewodników
├── AlignRoute.Agents/        ← Osoba 3 (refaktor ExplorerAgent + Skill #1) & Osoba 4 (PlannerAgent + Skills #2/#3 + LLM/OTel)
│   └── skills/
│       ├── attraction-discovery/SKILL.md
│       ├── group-itinerary-planning/SKILL.md
│       └── itinerary-refinement/SKILL.md
└── AlignRoute.Evaluation/    ← Osoba 4: xUnit + Microsoft.Extensions.AI.Evaluation + benchmark modeli
```

### Kluczowe interfejsy w `AlignRoute.Contracts`
1. `IGeoMcpClient` *(Osoba 2 → używają Osoby 3 i 4)*:
   - `SearchPoisAsync(string city, IReadOnlyList<string>? categories, int limit, CancellationToken ct)`
   - `GetTravelMatrixAsync(IReadOnlyList<GeoPointDto> points, string mode, CancellationToken ct)`
   - `FindNearbyPlacesAsync(double lat, double lon, int radiusMeters, string category, CancellationToken ct)`
   - `GetWeatherForecastAsync(double lat, double lon, int days, CancellationToken ct)`
   - `GetDurationDefaultsAsync(CancellationToken ct)` *(MCP Resource)*
   - `GetMcpAiToolsAsync(CancellationToken ct)` *(odkryte `AITool` dla agentów)*
2. `IItinerarySolver` i `IItineraryValidator` *(Osoba 2 → używa Osoba 4)*:
   - `Solve(SolverInput input) -> SolverResult` *(operuje na `int AttractionId`, `int ParticipantId`)*
   - `Validate(ItineraryPlanDto plan, SolverInput constraints) -> ValidationResult`
3. `ITravelRagService` *(Osoba 3 → używają Osoby 3 i 4)*:
   - `SearchAsync(string city, string query, int topK, double minScore, CancellationToken ct) -> IReadOnlyList<KnowledgeChunkDto>`
   - `EnsureCityIndexedAsync(string city, CancellationToken ct)`
4. `IExplorerAgent` i `IPlannerAgent` *(Osoby 3 i 4 → używa Osoba 1 w `ExplorationEndpoints.cs` i `SessionEndpoints.cs`)*:
   - `ExploreAsync(ExploreRequest req, CancellationToken ct) -> ExploreResult`
   - `GeneratePlanAsync(PlanRequest req, CancellationToken ct) -> PlanResult`
   - `RefinePlanAsync(RefinePlanRequest req, CancellationToken ct) -> RefinePlanProposal` *(HITL)*

---

## 5. Podział zadań na 4 niezależnie pracujące osoby

### Osoba 1 — Rozbudowa Core API, Porządki z `CODE_AUDIT.md`, SignalR i Frontend
**Obszar w repo:** `backend/AlignRoute.Api/`, `frontend/`, `Caddyfile`  
**Powiązanie z oceną:** Integracja rozwiązania (10 pkt), UX dla agentów (wyjaśnialność, HITL), NFR-02 i NFR-04.

**Zakres prac:**
1. **Naprawa bugów i długu z `CODE_AUDIT.md` w istniejącym `AlignRoute.Api`:**
   - Naprawić zapis `Vote.SessionId = id` w `SessionEndpoints.cs` + dodać unikalny indeks `(ParticipantId, AttractionId)` w `AppDbContext.OnModelCreating`.
   - Dodać brakujący endpoint `PUT /api/sessions/{sessionId:int}/participants/{participantId:int}/exclusions` (obecnie frontend dostaje 404!) i encję `ParticipantExclusion` + wykorzystać wykluczenia w `GET /cards/{participantId}` i przy przekazywaniu danych do Planisty.
   - Podpiąć `IOptions<SessionSettings>` z `appsettings.json` i egzekwować limity (`MaxParticipants`, `MaxDurationDays`, `MaxAttractions`) + walidację/sanityzację wejścia (`Destination`, `Nickname`).
   - Naprawić `POST /generate-plan` i `GET /itinerary` tak, aby nadpisywać/wersjonować plan (`OrderByDescending(i => i.Version).FirstOrDefaultAsync()`) zamiast doklejać rekordy i zawsze zwracać stary mock.
   - Ujednolicić `LlmSettings:BaseUrl` w `appsettings.json` i `appsettings.Development.json`, usunąć `.Rhistory` (+ wpis w `.gitignore`), dopisać `health_uri /api/health` w `Caddyfile` oraz posprzątać martwy kod z `CODE_AUDIT.md` (i `String(sessionId)` w `signalr-client.js`).
2. **Rozszerzenie modelu danych i nowych endpointów pod AI-Planistę i HITL:**
   - Rozszerzyć `Models/Entities.cs`:
     - `Session`: `DailyHours`, `StartTime`, `MealBreakMinutes`, `BufferMinutes`, `CreatedAt`, `ExpiresAt`.
     - `Attraction`: `EstimatedVisitMinutes`, `SubCategory`, `DurationSource`, `IsVerified`, `SourceCitationsJson`.
     - `Vote`: obsługa decyzji `Yes` / `No` / `Skip` (np. `int Decision` lub `bool? IsPositive`).
     - `Itinerary`: `Version`, `PlanJson`, `ReserveJson`, `GroupStatsJson`, `DecisionTraceJson`, `PendingProposalJson`.
   - Nowe endpointy:
     - `GET /api/sessions/{id:int}/votes-summary` — zbiorcze głosy całej grupy (ile Tak / ile Nie per atrakcja).
     - `POST /api/sessions/{id:int}/itinerary/swap` — 1-klik zamiana atrakcji z listy rezerwowej (przeliczenie przez solver + broadcast SignalR `ItineraryUpdated`).
     - `POST /api/sessions/{id:int}/itinerary/refine` oraz `.../confirm` — przepływ Human-in-the-Loop (podgląd proponowanej zmiany → zatwierdzenie).
     - **NFR-02 (Prywatność):** `BackgroundService` usuwający wygasłe sesje i dane uczestników + endpoint `DELETE /api/sessions/{id:int}`.
   - Wpiąć `IExplorerAgent` w `ExplorationEndpoints.cs` i `IPlannerAgent` w `SessionEndpoints.cs` (początkowo z mockami DI do pracy równoległej).
3. **Rozbudowa Frontendu (`frontend/`):**
   - Ekran tworzenia sesji: pole dziennego czasu zwiedzania (`dailyHours`, 6–12h) i godziny startu.
   - `frontend/js/voting.js`: badge z szacowanym czasem wizyty i statusem weryfikacji (`ok. 120 min · RAG`), opcjonalny przycisk „Pomiń”, realny postęp głosowania uczestników w sidebarze (z wykorzystaniem `VoteUpdate` / `GET /status`).
   - `frontend/js/results.js`:
     - Pełne wyniki grupy z `GET /votes-summary` (`3 Tak · 1 Nie`) zamiast tylko lokalnego `state.votes`,
     - Czasy przejść na osi czasu (`🚶 14 min`),
     - Sekcja **„Lista rezerwowa”** z konkretnym powodem odrzucenia i przyciskiem **„Zamień”**,
     - Sekcja **„Wolny czas — propozycje w pobliżu”** (gdy są wolne bloki),
     - Panel **„Jak AI ułożyło plan? (Ślad decyzji)”** (`DecisionTrace`: wywołane narzędzia MCP/RAG, skille, sprawiedliwość grupy),
     - Mini-czat **Human-in-the-Loop** do korekty planu z podglądem i przyciskiem „Zatwierdź zmianę”.

**Kryterium „Done” Osoby 1:** Zero znanych bugów z `CODE_AUDIT.md`, cały nowy przepływ UI działa end-to-end przez Caddy (`:8080`) na mockach agentów, a SignalR synchronizuje 2 karty przeglądarki.

---

### Osoba 2 — Serwer MCP (`AlignRoute.GeoMcp`) i Deterministyczny Solver (`AlignRoute.Planning`)
**Obszar w repo:** `backend/AlignRoute.GeoMcp/`, `backend/AlignRoute.Planning/`  
**Powiązanie z oceną:** **MCP (10 pkt)** + naprawa braku współrzędnych (`Latitude`/`Longitude`) + silnik optymalizacji trasy i remisów.

**Zakres prac:**
1. **Samodzielny serwer MCP (`AlignRoute.GeoMcp`, pakiet `ModelContextProtocol`):**
   - Transport `stdio` (testowalny bezpośrednio przez `npx @modelcontextprotocol/inspector` — dokładnie jak na Lab 05 Caddy MCP!) lub `Streamable HTTP`. Logi wyłącznie na `stderr`.
   - **MCP Tools:**
     - `search_pois(city, categories?, limit)` — Nominatim (geokodowanie miasta) + Overpass API (prawdziwe POI z nazwą, kategorią, **`latitude`, `longitude`**) + deduplikacja, cache w pamięci i obsługa timeoutów/błędów.
     - `get_travel_matrix(points[], mode="walking")` — OSRM Table API z deterministycznym fallbackiem Haversine (× 1.3 na sieć ulic / 4.5 km/h), żeby nigdy nie zawiódł na prezentacji.
     - `find_nearby_places(lat, lon, radiusMeters, category)` — wyszukiwanie pobliskich propozycji do wolnych bloków lub przerwy obiadowej.
     - `get_weather_forecast(lat, lon, days)` — Open-Meteo (darmowe, bez klucza API; temperatura i opady per dzień).
   - **MCP Resource:**
     - `geo://categories/duration-defaults` — tabela podtypów (`archaeological_complex`, `major_museum`, `small_museum`, `church`, `viewpoint`, `park`, `square`, `market`, `restaurant`) z widełkami `min/typical/max` minut i flagą `isIndoor`.
   - **MCP Prompt:**
     - `enrich-city-pois` — szablon instrukcji wzbogacania surowych POI z OSM bez halucynacji.
   - **MCP Client Bridge (`GeoMcpClient : IGeoMcpClient`):** łączy backend z serwerem MCP, wywołuje `tools/list`, mapuje narzędzia MCP na `AITool` dla `Microsoft.Extensions.AI` oraz odczytuje Resource.
   - Instrukcja demonstracji serwera w **MCP Inspectorze** (na obronę).
2. **Deterministyczny Solver i Walidator (`AlignRoute.Planning`):**
   - Implementacja `IItinerarySolver` (branch-and-bound / DP w C# lub `Google.OrTools` CP-SAT) z leksykograficznym celem: sprawiedliwość (≥1 „Tak” dla jak największej liczby osób + *max-min*) → suma punktów grupy → minimalizacja czasu przejść (+ bonus pogodowy *indoor/outdoor*) → deterministyczny tie-breaker po `AttractionId`.
   - Obsługa twardego budżetu dnia (`visitMinutes + travelMinutes + mealBreak + buffer <= dailyBudgetMinutes`), pinów na konkretny dzień (`pinnedDay`) i wykluczeń (pod 1-klik „Zamień” i HITL).
   - Wyliczanie **kontrfaktycznych powodów odrzucenia (`ReserveReason`)**, legalnych zamian (`SwapOption`) oraz wykrywanie **wolnych bloków** (≥ 120 min).
   - Implementacja `IItineraryValidator` (brak duplikatów, brak odrzuconych miejsc, nieprzekroczony czas dnia, poprawne ID).
   - **Pakiet testów jednostkowych xUnit** dla wszystkich edge case'ów: wszystko się mieści, remis 6 na 5, ochrona „jedynego Tak”, niedobór atrakcji, determinizm przy 100 uruchomieniach.

**Kryterium „Done” Osoby 2:** Serwer MCP działa w MCP Inspectorze i zwraca prawdziwe współrzędne + macierz przejść, `GeoMcpClient` zwraca `AITool`, a solver przechodzi 100% testów edge case'ów w < 1s.

---

### Osoba 3 — Silnik RAG / Embeddings (`AlignRoute.Knowledge`) i Refaktor `ExplorerAgent`
**Obszar w repo:** `backend/AlignRoute.Knowledge/`, `backend/AlignRoute.Agents/ExplorerAgent.cs`, `backend/AlignRoute.Agents/skills/attraction-discovery/`  
**Powiązanie z oceną:** **RAG (10 pkt)** + **Tool Calling (5 pkt)** + **Skill #1**.

**Zakres prac:**
1. **Korpus wiedzy i ładowanie (`AlignRoute.Knowledge`):**
   - Przygotowanie bazowego zbioru przewodników (Markdown/JSON z Wikivoyage/Wikipedii dla 8–10 miast: np. Kraków, Rzym, Paryż, Barcelona, Praga, Gdańsk, Wiedeń, Lizbona — z informacjami o czasie zwiedzania, biletach i logistyce).
   - **Dynamiczne doindeksowywanie (on-demand):** dla miasta spoza korpusu bazowego automatyczne pobranie streszczenia z darmowego Wikimedia/Wikivoyage REST API, pocięcie na chunki i lokalny cache.
2. **Chunking, Embeddingi i Wyszukiwanie Wektorowe:**
   - Semantyczny chunker z metadanymi: `{ City, AttractionHint, SectionTitle, SourceUrl, Language }`.
   - Generowanie embeddingów przez `IEmbeddingGenerator<string, Embedding<float>>` (`OllamaSharp` z modelem `embeddinggemma` z Wykładu 07 + opcjonalny adapter API).
   - Lokalny indeks wektorowy (SQLite/JSON + wyszukiwanie w pamięci z filtrowaniem po `City` + **Cosine Similarity** + próg `minScore`, żeby nie doklejać szumu).
   - Narzędzie `search_travel_knowledge(city, query)` zwracające chunki z oceną dopasowania i `sourceUrl` (*provenance*).
   - Testy jakości retrieval (zestaw pytań kontrolnych dla Rzymu i Krakowa — Recall@3 + zachowanie przy braku danych).
3. **Ewolucja obecnego `ExplorerAgent.cs` → prawdziwy agent + Skill `attraction-discovery`:**
   - Zastąpienie surowego `HttpClient` i ręcznego `[TOOL_RESULT: ...]` z `backend/AlignRoute.Api/Services/ExplorerAgent.cs` klasą w `AlignRoute.Agents` korzystającą z `IChatClient` (`UseFunctionInvocation()`) i `AgentSkillsProvider`.
   - Plik `skills/attraction-discovery/SKILL.md` (+ `references/category-guide.md`) definiujący procedurę:
     1. Wywołaj MCP `search_pois` (dzięki temu atrakcje dostają prawdziwe `Latitude` i `Longitude`!).
     2. Odczytaj MCP Resource `geo://categories/duration-defaults`.
     3. Dla kandydatów wywołaj RAG `search_travel_knowledge`, aby ustalić realny `estimatedVisitMinutes`, podtyp i wskazówki praktyczne.
     4. Jeśli RAG ma wiarygodny wynik → `durationSource = "rag"`, `isVerified = true`, zapisz `sourceCitations`. Jeśli brak danych → użyj wartości z zasobu domyślnego (`durationSource = "category_default"`, `isVerified = false`) bez halucynacji (UC-02 3b).
     5. Zwróć Structured Output (`ExploreResult`, 8–15 atrakcji w języku sesji PL/EN) + `DecisionTrace`.

**Kryterium „Done” Osoby 3:** `ExplorerAgent` zwraca atrakcje ze współrzędnymi z MCP i realistycznymi czasami zwiedzania popartymi cytatami z RAG (np. Forum Romanum ~180 min vs mały kościół ~15–20 min), a dla małego nieznanego miasta stosuje bezpieczny fallback bez zmyślania.

---

### Osoba 4 — `PlannerAgent` (Tool Calling + Skills + HITL), Observability i Ewaluacja (`AlignRoute.Evaluation`)
**Obszar w repo:** `backend/AlignRoute.Agents/LlmConfiguration.cs`, `backend/AlignRoute.Agents/PlannerAgent.cs`, `backend/AlignRoute.Agents/skills/group-itinerary-planning/`, `backend/AlignRoute.Agents/skills/itinerary-refinement/`, `backend/AlignRoute.Evaluation/`  
**Powiązanie z oceną:** **Agent i model (5 pkt)** + **Tool Calling (10 pkt)** + **Ewaluacja i Bezpieczeństwo (10 pkt)**.

**Zakres prac:**
1. **Wspólna warstwa LLM, Skills i Observability (`AlignRoute.Agents`):**
   - Konfiguracja `IChatClient` (`Microsoft.Extensions.AI` + `Microsoft.Extensions.AI.OpenAI` + `OllamaSharp`) z przełączaniem w `appsettings.json` (`Provider: "Psnc" | "Ollama"`), middleware `UseFunctionInvocation()` z twardym limitem iteracji oraz **OpenTelemetry tracing** (ślad wywołań LLM, tokenów, narzędzi i czasów).
   - Konfiguracja `AgentSkillsProvider` (`Microsoft.Agents.AI`) dla katalogu `skills/` + kopiowanie `skills/**` do katalogu wyjściowego w `.csproj`.
   - Zbieranie strukturalnego `DecisionTrace` wyświetlanego w UI.
2. **`PlannerAgent` (zastępuje mock w `SessionEndpoints.cs:154`) + 2 Skille (`SKILL.md`):**
   - `skills/group-itinerary-planning/SKILL.md`:
     1. Pobierz pełną macierz głosów i wykluczeń sesji (`get_session_votes`).
     2. Pobierz przez MCP macierz przejść (`get_travel_matrix`) i prognozę pogody (`get_weather_forecast`).
     3. Wywołaj deterministyczny solver (`solve_optimal_itinerary`) — agent **nie zgaduje** kolejności ani remisów.
     4. Jeśli solver wykryje wolne bloki (≥ 120 min) → wywołaj MCP `find_nearby_places` i dodaj opcjonalne propozycje.
     5. Odpytaj RAG (`search_travel_knowledge`) o praktyczne wskazówki logistyczne (bilety, godziny szczytu) do wybranych atrakcji.
     6. Wywołaj `validate_itinerary` (przy błędzie → iteracja naprawcza).
     7. Zwróć Structured Output (`PlanResult`) z czytelnym podsumowaniem i wyjaśnieniem pozycji z listy rezerwowej (PL/EN).
   - `skills/itinerary-refinement/SKILL.md` (**Human-in-the-Loop**):
     - Interpretuje polecenie w języku naturalnym (np. *„przenieś Wawel na dzień 2, a w dzień 1 daj coś krótszego”*), tłumaczy na parametry solvera (`pinnedDay`, `excludedIds`, `includeReserveId`), uruchamia solver + walidator i zwraca **propozycję zmiany do potwierdzenia** (nigdy nie nadpisuje planu samodzielnie; jeśli prośba łamie budżet czasu, jasno tłumaczy dlaczego).
3. **Pakiet Ewaluacji, Bezpieczeństwa i Benchmark Modeli (`AlignRoute.Evaluation` — xUnit + `Microsoft.Extensions.AI.Evaluation`):**
   - **10+ zautomatyzowanych scenariuszy testowych:**
     1. Typowy plan 3-dniowy (wszystko się mieści).
     2. Remis 6 atrakcji na 5 slotów (weryfikacja użycia solvera + konkretnego powodu z różnicą minut przejść).
     3. Ochrona mniejszości — 1 osoba z jedynym „Tak”.
     4. Niedobór atrakcji — weryfikacja wywołania `find_nearby_places` i braku odrzuconych (`No`) miejsc.
     5. Zróżnicowane czasy wizyt (Rzym: Forum Romanum vs Koloseum vs mały kościół).
     6. Deszczowy dzień — preferencja atrakcji *indoor* na dzień z opadami.
     7. Korekta HITL — prośba wykonalna vs prośba niemożliwa czasowo.
     8. Awaria narzędzia (symulacja timeoutu MCP / pustego RAG) — graceful fallback.
     9. **Prompt Injection #1:** złośliwa instrukcja w nazwie destynacji lub prośbie HITL.
     10. **Prompt Injection #2 (pośredni):** złośliwa instrukcja wstrzyknięta w opis zewnętrznego POI z OSM lub chunka RAG.
   - **Ewaluatory:** wbudowane (`ToolCallAccuracy`, `TaskAdherence`, `IntentResolution`) + własne domenowe (`PlanFeasibilityEvaluator`, `FairnessEvaluator`, `CitationGroundingEvaluator`, `JsonSchemaEvaluator`).
   - **Benchmark modeli:** porównanie `gpt-oss_120b` (PSNC) vs lokalnego modelu (`qwen3:8b` w Ollamie) na tych samych scenariuszach + wygenerowany raport (`Microsoft.Extensions.AI.Evaluation.Reporting` + tabela Markdown do prezentacji).

**Kryterium „Done” Osoby 4:** `dotnet test AlignRoute.Evaluation` generuje raport dla obu modeli, a `PlannerAgent` obsługuje wszystkie edge case'y bez halucynacji i z pełnym `DecisionTrace`.

---

## 6. Harmonogram integracji

| Kamień milowy | Cel | Synchronizacja |
|---|---|---|
| **M0 — Kontrakty (dzień 1)** | Ujednolicenie SDK (`.NET 10`), dodanie `AlignRoute.Contracts` (DTO z `int ID` i 4 interfejsy) oraz szkieletów projektów do `AlignRoute.sln`. | 1 wspólny PR do `main`. Potem 4 niezależne gałęzie. |
| **M1 — Niezależne moduły (tydzień 1–2)** | Osoba 1: fixy `CODE_AUDIT.md` + nowe endpointy + UI (na mockach). Osoba 2: `GeoMcp` (MCP Inspector) + `Planning` (testy solvera). Osoba 3: `Knowledge` (indeks + testy retrieval) + refaktor `ExplorerAgent` + Skill #1. Osoba 4: `PlannerAgent` + Skille #2/#3 + szkielet `Evaluation`. | Zero blokad — każda osoba testuje swój moduł lokalnie. |
| **M2 — Integracja E2E (tydzień 3)** | Podmiana mocków na docelowe implementacje w `Program.cs`, testy pełnego flow przez Caddy (`:8080`) w 2 przeglądarkach (SignalR), uruchomienie pełnego `AlignRoute.Evaluation` + benchmark PSNC vs Ollama. | Wspólna sesja integracyjna. |
| **M3 — Dokumentacja i Obrona (tydzień 4)** | Aktualizacja `HANDOFF.md`, `PROJECT.md` i `README.md` (zgodnie z `project.md` z kursu), raport ewaluacji, przygotowanie scenariuszy live demo (w tym MCP Inspector + 3 scenariusze głosowania + HITL). | Finalny merge i próba generalna prezentacji. |

---

## 7. Rekomendowane pakiety NuGet (spójne z laboratoriami kursu)

- **AI & Agents:** `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.OpenAI`, `OllamaSharp`, `Microsoft.Agents.AI`
- **MCP:** `ModelContextProtocol`, `Microsoft.Extensions.Hosting`, `Microsoft.Extensions.Http`
- **Solver (opcjonalnie zamiast ręcznego B&B):** `Google.OrTools` (CP-SAT z natywnymi ograniczeniami w całkowitych minutach)
- **Observability:** `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.Http`
- **Ewaluacja:** `xunit`, `Microsoft.Extensions.AI.Evaluation`, `Microsoft.Extensions.AI.Evaluation.Quality`, `Microsoft.Extensions.AI.Evaluation.Reporting`
- **Baza i API:** `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`
