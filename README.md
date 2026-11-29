# HelpDesk IT

Aplikacja internetowa do obsługi zgłoszeń informatycznych w małej organizacji (projekt zaliczeniowy — *Programowanie aplikacji internetowych*, SWPW Płock).

## Stos technologiczny
- **Backend i UI:** ASP.NET Core MVC, .NET 10 (`global.json`: `10.0.404`), Razor, CSS (WCAG 2.2 AA).
- **Dane i konta:** Entity Framework Core 10, SQL Server (LocalDB lokalnie / SQL Server Linux w Dockerze), ASP.NET Core Identity.
- **Kontenery i CI:** wieloetapowy `Dockerfile` (użytkownik `app`, non-root), `docker-compose.yml` z nazwanym wolumenem bazy oraz GitHub Actions (`.github/workflows/ci.yml`).
- **Testy:** xUnit + `Microsoft.AspNetCore.Mvc.Testing` (+ Testcontainers.MsSql dla testów SQL Server).

## Struktura repozytorium
- `src/HelpDesk.Web` — aplikacja ASP.NET Core MVC
- `tests/HelpDesk.Tests` — testy automatyczne
- `docs/` — specyfikacja, diagramy UML/ERD (SVG + Mermaid) i interaktywne makiety ekranów
- `.github/workflows/ci.yml` — potok CI (restore `--locked-mode`, build, test, docker build)

## Uruchomienie lokalne (Windows + LocalDB)

1. Wymagania: **.NET 10 SDK** (`10.0.404` lub nowsza poprawka `10.0.x`), SQL Server LocalDB (z Visual Studio 2026).
2. Skonfiguruj hasła startowe poza repozytorium przez `user-secrets` (nigdy nie zapisuj haseł w plikach repo):
   ```powershell
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:AdminEmail" "admin@helpdesk.local"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:AdminPassword" "<TwojeSilneHaslo!1>"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:IncludeDemoData" "true"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:DemoPassword" "<HasloDemo!1>"
   ```
3. Przywróć pakiety i zastosuj migracje do LocalDB:
   ```powershell
   dotnet restore --locked-mode
   dotnet ef database update --project src/HelpDesk.Web
   ```
   *(Lub w Visual Studio: Konsola menedżera pakietów → `Update-Database`.)*
4. Uruchom aplikację:
   ```powershell
   dotnet run --project src/HelpDesk.Web
   ```
   Aplikacja wystartuje pod `https://localhost:7142`. Endpoint diagnostyczny: `https://localhost:7142/health`.

## Uruchomienie w kontenerach (Docker Compose)

1. Skopiuj `.env.example` do `.env` i uzupełnij własne silne hasła (plik `.env` jest ignorowany przez Git):
   ```powershell
   Copy-Item .env.example .env
   ```
2. Zbuduj i uruchom aplikację wraz z SQL Server (dane bazy zapisywane są w trwałym wolumenie `helpdesk_sqldata`):
   ```powershell
   docker compose up --build
   ```
3. Otwórz `http://localhost:8080` oraz sprawdź stan pod `http://localhost:8080/health`.

## Testy automatyczne

```powershell
dotnet test HelpDesk.sln --verbosity normal
```

## Zasady bezpieczeństwa w repozytorium
- Żadne hasła, tokeny ani connection stringi z hasłami nie trafiają do repozytorium (ani historii Git).
- Pakiety NuGet są zarządzane centralnie w `Directory.Packages.props` i zamrożone plikami `packages.lock.json`.
- Aplikacja w kontenerze działa jako użytkownik inny niż `root` (`USER app`).
