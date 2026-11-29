# Changelog

Wszystkie istotne zmiany w projekcie HelpDesk IT są dokumentowane w tym pliku.
Format oparty na [Keep a Changelog](https://keepachangelog.com/pl/1.1.0/), wersjonowanie zgodne z [SemVer](https://semver.org/).

## [1.0.0] - 2026-11-29

### Dodano
- Dokumentację Etapu 1: specyfikacja, diagramy UML/ERD (SVG + Mermaid) oraz interaktywne makiety ekranów `E-02`–`E-05` i widoków mobilnych (`docs/`).
- Szkielet repozytorium: `global.json` (.NET 10.0.404), centralne zarządzanie pakietami (`Directory.Packages.props`), pliki blokad (`packages.lock.json`), `Dockerfile` (non-root) i `docker-compose.yml` z SQL Server.
- Workflow CI w GitHub Actions (`.github/workflows/ci.yml`) z przywracaniem pakietów w trybie `--locked-mode`, testami i budową obrazu kontenera.
- Model danych EF Core 10 (`ApplicationUser`, `Category`, `Ticket`, `Comment`), konfigurację ASP.NET Core Identity, idempotentny seed danych, endpoint `/health` oraz obsługę logowania i wylogowania (`WF-01`).
- Etap 3: zarządzanie kategoriami (`CategoriesController`, `PU-08`), tworzenie i odczyt zgłoszeń (`TicketsController`, `PU-02`/`PU-03`), izolacja danych zgłaszającego (`404` dla cudzych spraw), wyszukiwanie/filtry/stronicowanie, strefa czasowa `Europe/Warsaw`, widok kart mobilnych oraz testy `TicketsAndCategoriesTests`.
- Etap 4: wydzielony serwis `TicketWorkflowService`, przejęcie zgłoszenia z kontrolą współbieżności `RowVersion` (`PU-04`), dodawanie komentarzy w otwartych sprawach (`PU-05`), rozwiązywanie przez przypisanego opiekuna (`PU-06`), logowanie zdarzeń `WN-12` oraz testy `TicketWorkflowTests` (`T-07`–`T-09`).
- Etap 5: panel zarządzania kontami i rolami (`UsersController`, `UserManagementService`, `E-06`, `WF-02`) z ochroną ostatniego aktywnego administratora i opiekuna otwartych spraw, ekran „Moje konto” ze zmianą hasła (`E-08`, `WF-03`), logi `WN-12` oraz testy `UsersAndPasswordTests` (`T-02`, `T-03`, `T-14`). Domknięto 100% wymagań funkcjonalnych MUST (`WF-01`–`WF-15`).
- Etap 6 i 7: weryfikację kopii zapasowej i odtworzenia SQL Server (`T-13`), pomiar wydajności na 1003 zgłoszeniach (`T-15`), raport testów `docs/Raport-Testow.md` (`T-01`–`T-19`) oraz dokumentację końcową realizacji `docs/Dokumentacja-Koncowa.md`.
