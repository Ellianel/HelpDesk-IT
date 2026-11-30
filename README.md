# HelpDesk IT

[![CI](https://github.com/Ellianel/HelpDesk-IT/actions/workflows/ci.yml/badge.svg)](https://github.com/Ellianel/HelpDesk-IT/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![Wersja](https://img.shields.io/badge/wersja-v1.0.0-0A7E3B)
![Licencja MIT](https://img.shields.io/badge/licencja-MIT-blue)

Aplikacja internetowa do obsługi zgłoszeń informatycznych w małej organizacji — zastępuje rozproszone zgłoszenia z telefonu, maila i komunikatorów jednym systemem z przypisaniem opiekuna, historią komentarzy oraz kontrolą statusów.

| Pole | Wartość |
| --- | --- |
| **Uczelnia** | Szkoła Wyższa im. Pawła Włodkowica w Płocku |
| **Kierunek / Przedmiot** | Informatyka — *Programowanie aplikacji internetowych* |
| **Autorzy** | Michał Niekłań, Marcin Szychta |
| **Wersja / Rok** | `v1.0.0` (2026) |

---

## Zakres funkcjonalny i role

Aplikacja realizuje pełny cykl życia zgłoszenia (**`Nowe` → `W realizacji` → `Rozwiązane`**) z priorytetami (`Niski`, `Średni`, `Wysoki`) oraz obsługuje **3 łączalne role**:

| Rola | Zakres uprawnień w aplikacji |
| --- | --- |
| **Zgłaszający** (`Requester`) | Tworzy zgłoszenia, przegląda **wyłącznie własne** sprawy i komentarze (cudze ID zwraca `404`), korzysta z własnego pulpitu statystyk. |
| **Pracownik helpdesku** (`Agent`) | Widzi wszystkie zgłoszenia (wyszukiwanie, filtry, paginacja), przejmuje nieprzydzielone sprawy z kontrolą współbieżności `RowVersion`, komentuje i zamyka przypisane sprawy z opisem rozwiązania. |
| **Administrator** (`Admin`) | Zakłada i dezaktywuje konta (brak publicznej rejestracji), zarządza rolami (z ochroną ostatniego aktywnego administratora i opiekuna otwartych spraw) oraz słownikiem kategorii. Czysty Administrator **nie ma wglądu w treść zgłoszeń**. |

**Kluczowe mechanizmy jakości i bezpieczeństwa:**
- natychmiastowe wygaszanie aktywnej sesji po dezaktywacji konta (`OnValidatePrincipal`),
- globalna ochrona anty-CSRF (`AutoValidateAntiforgeryTokenAttribute`), automatyczne eskapowanie Razor (XSS), dedykowane ViewModele (ochrona przed over-postingiem), blokada konta po 5 błędnych próbach,
- dezaktywacja kont i kategorii (`IsActive`) zamiast fizycznego `DELETE` (`DeleteBehavior.Restrict`),
- logowanie zdarzeń bezpieczeństwa (`WN-12`) bez haseł i treści zgłoszeń,
- dostępność cyfrowa **WCAG 2.2 AA**: nawigacja klawiaturą, skip-link, pasek `Kontrast` / `A+` / `Domyślne` (`localStorage`), responsywny widok kart mobilnych (`360 px`), strona informacji (`/Home/Info`).

---

## Podgląd aplikacji (zrzuty ekranu)

> **TODO (Marcin — PR #5):** zapisz poniższe zrzuty w katalogu `docs/zrzuty/`, a następnie usuń komentarze HTML `<!-- ... -->` i tę ramkę, żeby obrazki wyświetlały się bezpośrednio na GitHubie.

### 1. Pulpit i lista zgłoszeń (`E-02`, `E-03`)
*Do dodania: `docs/zrzuty/rys06-pulpit-i-lista.png` (widok desktop dla `helpdesk@example.local`) oraz `docs/zrzuty/rys06b-lista-mobile.png` (układ kart w DevTools `360×800`).*
<!-- ![Pulpit i lista zgłoszeń](docs/zrzuty/rys06-pulpit-i-lista.png) -->
<!-- ![Lista zgłoszeń — widok mobilny 360 px](docs/zrzuty/rys06b-lista-mobile.png) -->

### 2. Szczegóły zgłoszenia, komentarze i rozwiązanie (`E-05`)
*Do dodania: `docs/zrzuty/rys08-szczegoly-zgloszenia.png` (widok `/Tickets/Details/{id}` z opisem, komentarzami i sekcją przejęcia/rozwiązania).*
<!-- ![Szczegóły zgłoszenia](docs/zrzuty/rys08-szczegoly-zgloszenia.png) -->

### 3. Panel administracyjny — konta i kategorie (`E-06`, `E-07`)
*Do dodania: `docs/zrzuty/rys09-admin-konta-kategorie.png` (widok `/Users` oraz `/Categories` dla `admin@helpdesk.local`).*
<!-- ![Panel administracyjny](docs/zrzuty/rys09-admin-konta-kategorie.png) -->

### 4. Dostępność WCAG 2.2 AA — tryb wysokiego kontrastu i `A+` (`E-08`, `E-09`)
*Do dodania: `docs/zrzuty/rys10-moje-konto-i-kontrast.png` (ekran `/Account/Manage` lub `/Home/Info` z włączonym trybem `Kontrast` + `A+`).*
<!-- ![Tryb wysokiego kontrastu i powiększonego tekstu](docs/zrzuty/rys10-moje-konto-i-kontrast.png) -->

*(Pozostałe zrzuty dokumentacyjne: `rys05-logowanie-i-health.png`, `rys07-nowe-zgloszenie.png`, `rys11-ci-i-docker.png` trafiają do [Dokumentacja-Koncowa.md](docs/Dokumentacja-Koncowa.md).)*

---

## Stos technologiczny

- **Backend i UI:** ASP.NET Core MVC, .NET 10 (`global.json`: `10.0.404`), Razor, semantyczny HTML5 + CSS3 (WCAG 2.2 AA).
- **Dane i konta:** Entity Framework Core 10 (Code-First + migracje), SQL Server (LocalDB lokalnie / SQL Server 2022 Linux w Dockerze), ASP.NET Core Identity.
- **Kontenery i CI:** wieloetapowy `Dockerfile` (użytkownik non-root `app`), `docker-compose.yml` z healthcheckiem i trwałym wolumenem `helpdesk_sqldata`, GitHub Actions (`.github/workflows/ci.yml`).
- **Testy i weryfikacja:** `xUnit` + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory` z bazą SQLite in-memory dla szybkiego CI) oraz weryfikacja na SQL Server 2022 w Docker Compose (kopia zapasowa/odtworzenie `T-13`, pomiar wydajności `T-15`).

---

## Dokumentacja projektu

- [Dokumentacja końcowa projektu](docs/Dokumentacja-Koncowa.md) — architektura, opis realizacji, listingi kodu, bibliografia
- [Specyfikacja wymagań (`WF`, `WN`, `DA`, `PU`)](docs/Specyfikacja-HelpDesk.md) — pełna analiza i wymagania projektu
- [Raport z testów (`T-01`–`T-19`)](docs/Raport-Testow.md) — wyniki testów automatycznych, backup/restore i pomiarów wydajności
- [Diagramy UML i ERD](docs/Diagramy.md) — przypadki użycia, ERD i diagram sekwencji (`.svg` + Mermaid)
- [Makiety ekranów](docs/Makiety.md) — opis oraz interaktywny prototyp `docs/makiety/makiety-helpdesk.html`
- [Historia zmian (CHANGELOG)](CHANGELOG.md)

---

## Uruchomienie w kontenerach (Docker Compose — najszybsze)

1. Skopiuj `.env.example` do `.env` i uzupełnij **własne silne hasła** (plik `.env` jest ignorowany przez Git):
   ```powershell
   Copy-Item .env.example .env
   ```
2. Zbuduj i uruchom aplikację wraz z SQL Server (dane bazy zapisywane są w trwałym wolumenie `helpdesk_sqldata`):
   ```powershell
   docker compose up --build
   ```
3. Otwórz aplikację pod `http://localhost:8080` oraz diagnostykę pod `http://localhost:8080/health`.

## Uruchomienie lokalne (Windows + LocalDB)

1. Wymagania: **.NET 10 SDK** (`10.0.404` lub nowsza poprawka `10.0.x`), SQL Server LocalDB (z Visual Studio 2026).
2. Skonfiguruj hasła startowe poza repozytorium przez `user-secrets`:
   ```powershell
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:AdminEmail" "admin@helpdesk.local"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:AdminPassword" "<TwojeSilneHaslo!1>"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:IncludeDemoData" "true"
   dotnet user-secrets --project src/HelpDesk.Web set "Seed:DemoPassword" "<HasloDemo!1>"
   ```
3. Przywróć pakiety i zastosuj migracje do LocalDB (`ConnectionStrings:DefaultConnection` jest skonfigurowany w `appsettings.Development.json`):
   ```powershell
   dotnet restore --locked-mode
   dotnet ef database update --project src/HelpDesk.Web
   ```
   *(Lub w Visual Studio: Konsola menedżera pakietów → `Update-Database`.)*
4. Uruchom aplikację:
   ```powershell
   dotnet run --project src/HelpDesk.Web
   ```
   Aplikacja wystartuje pod `https://localhost:7142`, endpoint diagnostyczny: `https://localhost:7142/health`.

---

## Fikcyjne konta demonstracyjne (seed lokalny)

Przy uruchomieniu z flagą `SEED_INCLUDE_DEMO_DATA=true` (`Seed:IncludeDemoData = true`) idempotentny `DbInitializer` tworzy fikcyjne konta demonstracyjne. **Hasła nie są przechowywane w repozytorium** — pochodzą wyłącznie z lokalnego pliku `.env` lub `user-secrets`.

| Rola | Fikcyjny e-mail (`.local`) | Źródło hasła |
| --- | --- | --- |
| **Administrator** | `admin@helpdesk.local` | `SEED_ADMIN_PASSWORD` / `Seed:AdminPassword` |
| **Pracownik helpdesku + Zgłaszający** | `helpdesk@example.local` | `SEED_DEMO_PASSWORD` / `Seed:DemoPassword` |
| **Zgłaszający 1** | `anna.nowak@example.local` | `SEED_DEMO_PASSWORD` / `Seed:DemoPassword` |
| **Zgłaszający 2** | `marek.zielinski@example.local` | `SEED_DEMO_PASSWORD` / `Seed:DemoPassword` |

---

## Testy automatyczne i podsumowanie weryfikacji

```powershell
dotnet test HelpDesk.sln --verbosity normal
```

- **Testy automatyczne xUnit:** `19/19` zaliczonych (w tym izolacja `404`, współbieżność `RowVersion`, blokada anty-CSRF, XSS, dezaktywacja aktywnej sesji, ochrona ostatniego admina).
- **Kopia zapasowa i odtworzenie SQL Server (`T-13`):** `BACKUP`/`RESTORE` zakończone zgodnością wierszy `1:1` we wszystkich 4 tabelach.
- **Wydajność na 1003 zgłoszeniach (`T-15`):** mediana czasu odpowiedzi `/Tickets` = **`47,54 ms`**, `/Tickets/Details` = **`22,88 ms`** (próg `≤ 1000 ms`).
- **CI (GitHub Actions):** każdy push i PR uruchamia `dotnet restore --locked-mode`, `dotnet build`, `dotnet test` oraz `docker build`.

---

## Struktura repozytorium i bezpieczeństwo

```text
src/HelpDesk.Web        aplikacja ASP.NET Core MVC (.NET 10)
tests/HelpDesk.Tests    19 testów integracyjnych xUnit (WebApplicationFactory)
docs/                   specyfikacja, raport testów, diagramy SVG/Mermaid, makiety HTML
.github/workflows/      potok CI (restore --locked-mode, build, test, docker build)
```

- Żadne hasła, tokeny ani connection stringi z hasłami nie trafiają do repozytorium (ani historii Git).
- Pakiety NuGet są zarządzane centralnie w `Directory.Packages.props` i zamrożone plikami `packages.lock.json`.
- Aplikacja w kontenerze działa jako użytkownik nieuprzywilejowany (`USER app`, `uid=1654`).
- Licencja: **MIT** ([LICENSE](LICENSE)).
