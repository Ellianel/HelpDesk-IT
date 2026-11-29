# Changelog

Wszystkie istotne zmiany w projekcie HelpDesk IT są dokumentowane w tym pliku.
Format oparty na [Keep a Changelog](https://keepachangelog.com/pl/1.1.0/), wersjonowanie zgodne z [SemVer](https://semver.org/).

## [Unreleased]

### Dodano
- Dokumentację Etapu 1: specyfikacja v0.4, diagramy UML/ERD (SVG + Mermaid) oraz interaktywne makiety ekranów `E-02`–`E-05` i widoków mobilnych (`docs/`).
- Szkielet repozytorium: `global.json` (.NET 10.0.404), centralne zarządzanie pakietami (`Directory.Packages.props`), pliki blokad (`packages.lock.json`), `Dockerfile` (non-root) i `docker-compose.yml` z SQL Server.
- Workflow CI w GitHub Actions (`.github/workflows/ci.yml`) z przywracaniem pakietów w trybie `--locked-mode`, testami i budową obrazu kontenera.
- Model danych EF Core 10 (`ApplicationUser`, `Category`, `Ticket`, `Comment`), konfigurację ASP.NET Core Identity, idempotentny seed danych, endpoint `/health` oraz obsługę logowania i wylogowania (`WF-01`).
- Pierwsze testy automatyczne w `tests/HelpDesk.Tests`.
- Etap 3: zarządzanie kategoriami (`CategoriesController`, `PU-08`), tworzenie i odczyt zgłoszeń (`TicketsController`, `PU-02`/`PU-03`), izolacja danych zgłaszającego (`404` dla cudzych spraw), wyszukiwanie/filtry/stronicowanie, strefa czasowa `Europe/Warsaw`, widok kart mobilnych oraz testy `TicketsAndCategoriesTests`.
