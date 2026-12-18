# AlignRoute

Aplikacja webowa do wspólnego planowania grupowych wycieczek: organizator tworzy sesję, AI-Eksplorator generuje propozycje atrakcji, uczestnicy głosują (swipe), a wyniki są synchronizowane na żywo przez SignalR.

## Co obecnie działa w repo

* **Backend (`backend/AlignRoute.Api/`, .NET 10, Minimal API + EF Core + SQLite + SignalR):**
  * Tworzenie i dołączanie do sesji kodem (`/api/sessions`), głosowanie (`/vote`), oznaczanie końca głosowania (`/done`), healthcheck (`/api/health`) oraz hub SignalR (`/hub`).
  * `ExplorerAgent` (`/api/sessions/{id}/explore`) — generuje listę atrakcji przez PSNC LLM API (`gpt-oss_120b`).
  * Generowanie planu (`/api/sessions/{id}/generate-plan`) zwraca obecnie statyczny mock JSON (właściwy AI-Planista w budowie — patrz [PLAN_ROZWOJU.md](PLAN_ROZWOJU.md)).
* **Frontend (`frontend/`, vanilla HTML/CSS/JS + Leaflet + SignalR):**
  * SPA z ekranami: Landing, Create, Join, Lobby, Voting, Results.
  * Działa za bramą Caddy na względnych ścieżkach `/api` i `/hub` (a bez backendu przełącza się w tryb mockowy).
* **Brama (`Caddyfile`):** serwuje `frontend/` na `http://localhost:8080` i przekierowuje `/api/*` oraz `/hub*` na backend (`localhost:5038`).

## Wymagania

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Caddy](https://caddyserver.com/docs/install) (np. `winget install CaddyServer.Caddy` na Windows lub `brew install caddy` na macOS)
* Klucz API do PSNC (`llm.hpc.psnc.pl`) — wymagany do generowania atrakcji przez `ExplorerAgent`

## Uruchomienie lokalne

### 1. Skonfiguruj klucz API PSNC (jednorazowo)

Najwygodniej przez .NET User Secrets (klucz nie trafi do gita):

```powershell
cd backend/AlignRoute.Api
dotnet user-secrets set "LlmSettings:ApiKey" "TWÓJ_KLUCZ_PSNC"
```

Alternatywnie można ustawić zmienną środowiskową `LlmSettings__ApiKey` przed uruchomieniem backendu.

### 2. Uruchom backend (Terminal 1)

```powershell
cd backend/AlignRoute.Api
dotnet run
```

Backend wystartuje na `http://localhost:5038` (baza SQLite `alignroute-dev.db` utworzy się automatycznie).

### 3. Uruchom Caddy (Terminal 2)

W katalogu głównym repozytorium (tam, gdzie znajduje się `Caddyfile`):

```powershell
caddy run
```

Otwórz aplikację w przeglądarce pod adresem **`http://localhost:8080`** (nie wchodź bezpośrednio na port `5038`).

### Udostępnianie znajomym (opcjonalnie, ngrok)

Ponieważ Caddy wystawia frontend, API i SignalR na jednym porcie, wystarczy jeden tunel:

```powershell
ngrok http 8080
```

## Dokumenty robocze

* [PLAN_ROZWOJU.md](PLAN_ROZWOJU.md) — docelowa architektura i podział zadań zespołu.
* [CODE_AUDIT.md](CODE_AUDIT.md) — lista zidentyfikowanych braków i martwego kodu do posprzątania.
