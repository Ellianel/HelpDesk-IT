# Makiety interfejsu i wytyczne UI — HelpDesk IT

Zestaw makiet przygotowany w ramach **Etapu 1** zgodnie z sekcją 5.2 i sekcją 2.7 [Specyfikacji HelpDesk IT (v0.3)](Specyfikacja-HelpDesk.md).

## 1. Interaktywny prototyp makiet (offline)

Plik: [makiety-helpdesk.html](makiety/makiety-helpdesk.html)

Otwórz plik w dowolnej przeglądarce (nie wymaga internetu ani serwera). Zawiera:
- **E-02: Pulpit (Desktop)** — 3 klikalne liczniki (`Nowe`, `W realizacji`, `Rozwiązane`), kontekst roli, pasek dostępności i stopkę z odnośnikami do deklaracji dostępności oraz `E-09`.
- **E-03: Lista zgłoszeń (Desktop)** — wyszukiwanie po numerze/tytule, filtry statusu/priorytetu/kategorii, tabela z nagłówkami `scope="col"`, stronicowanie oraz przełącznik stanu **„Brak wyników”**.
- **E-04: Nowe zgłoszenie (Desktop)** — formularz z ostrzeżeniem o niewpisywaniu haseł, polami wymaganymi i przełącznikiem stanu **„Błędy walidacji”** (podsumowanie błędów + komunikaty przy polach).
- **E-05: Szczegóły zgłoszenia (Desktop)** — metadane, statusy i priorytety z ikoną i tekstem (nie sam kolor), historia komentarzy oraz panel akcji pracownika (`Podejmij` / `Rozwiąż`).
- **Reprezentatywne ekrany mobilne (360 px)** — `E-03` w układzie kart (bez poziomego przewijania) oraz `E-05` z przyciskiem przejęcia sprawy.

Górny pasek sterujący pozwala na żywo przełączać:
1. **Wysoki kontrast** (`DA-04`, `DA-08`),
2. **Większy tekst** (`DA-05`, `DA-08`),
3. **Podświetlenie fokusu klawiatury** (`DA-01`),
4. **Stan pusty w E-03** oraz **błędy walidacji w E-04**.

---

## 2. Mapa nawigacji i powiązań ekranów (E-01 – E-09)

```mermaid
flowchart TD
    E01["E-01: Logowanie"] -->|Zgłaszający / Helpdesk| E02["E-02: Pulpit"]
    E01 -->|Tylko Administrator| E06["E-06: Konta i role"]
    E02 -->|Kliknięcie licznika| E03["E-03: Lista zgłoszeń (z filtrem)"]
    E02 --> E04["E-04: Nowe zgłoszenie"]
    E03 --> E04
    E03 -->|Wybór sprawy| E05["E-05: Szczegóły zgłoszenia"]
    E04 -->|Zapis POST-Redirect-GET| E05
    E06 --> E07["E-07: Kategorie"]
    E02 -.-> E08["E-08: Moje konto (hasło, wylogowanie)"]
    E01 -.-> E09["E-09: Informacje, dostępność, cookies"]
    E02 -.-> E09
```

---

## 3. Paleta kolorów, typografia i responsywność (WCAG 2.2 AA)

| Element | Tryb domyślny | Tryb wysokiego kontrastu | Minimalny kontrast |
| --- | --- | --- | --- |
| Tekst główny na tle | `#0F172A` na `#FFFFFF` | `#FFFFFF` na `#000000` | > 15:1 (cel ≥ 4,5:1) |
| Tekst pomocniczy | `#475569` na `#FFFFFF` | `#E5E7EB` na `#000000` | > 7:1 (cel ≥ 4,5:1) |
| Przycisk główny | `#FFFFFF` na `#1D4ED8` | `#000000` na `#FACC15` | > 6,5:1 (cel ≥ 4,5:1) |
| Pasek nawigacji | `#FFFFFF` na `#1E3A8A` | `#FACC15` na `#000000` | > 10:1 (cel ≥ 4,5:1) |
| Fokus klawiatury | obrys `3px solid #D97706` | obrys `3px solid #38BDF8` | wyraźny, ≥ 3:1 |
| Błąd formularza | `#991B1B` na `#FEF2F2` | `#FF9999` na `#1F0000` | > 7:1 + tekstowy opis |

- **Typografia:** bezszeryfowy font systemowy (`Segoe UI / system-ui / Arial`), rozmiar bazowy `15–16 px`, wysokość linii `1.5`, skalowanie do `200%` bez utraty funkcji.
- **Punkty przełamania (`WN-07`):** `360 px` (mobile — karty zamiast tabeli), `768 px` (tablet — zwijane filtry), `1440 px` (desktop — pełna tabela i układ dwukolumnowy w `E-05`).
- **Format tytułów (`DA-09`):** `Nazwa ekranu – HelpDesk IT` (np. `Lista zgłoszeń – HelpDesk IT`).
- **Oznaczanie stanów (`DA-03`):** każdy status i priorytet łączy ikonę tekstową z etykietą słowną (`● Nowe`, `◐ W realizacji`, `✓ Rozwiązane`; `▲ Wysoki`, `■ Średni`, `▼ Niski`).
