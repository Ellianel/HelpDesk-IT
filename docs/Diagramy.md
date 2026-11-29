# Diagramy projektu — HelpDesk IT

Zestaw diagramów przygotowany w ramach **Etapu 1** na podstawie [Specyfikacji HelpDesk IT (v0.3)](Specyfikacja-HelpDesk.md).
Wszystkie pliki w folderze `diagramy/` są zapisane w formacie wektorowym **SVG** (można je otworzyć w przeglądarce lub bezpośrednio wstawić do Worda / LibreOffice bez utraty jakości).

---

## 1. Diagram przypadków użycia (UML)

Plik: [diagram-przypadkow-uzycia.svg](diagramy/diagram-przypadkow-uzycia.svg)

Pokazuje trzy role systemu (**Zgłaszający**, **Pracownik helpdesku**, **Administrator**) oraz granice aplikacji **HelpDesk IT** wraz z przypadkami użycia `PU-01` – `PU-08` i funkcjami wspólnymi (`WF-03`, `WF-13`, `WF-14`).

```mermaid
flowchart LR
    Z([Zgłaszający])
    P([Pracownik helpdesku])
    A([Administrator])

    subgraph HelpDesk["System: HelpDesk IT"]
        PU01["PU-01: Logowanie i wylogowanie"]
        WF03["WF-03: Zmiana własnego hasła"]
        WF14["WF-14: Ustawienia dostępności"]
        PU02["PU-02: Utworzenie zgłoszenia"]
        PU03["PU-03: Wyszukanie i odczyt spraw"]
        WF13["WF-13: Pulpit i liczniki"]
        PU05["PU-05: Dodanie komentarza"]
        PU04["PU-04: Przejęcie wolnego zgłoszenia"]
        PU06["PU-06: Rozwiązanie zgłoszenia"]
        PU07["PU-07: Zarządzanie kontami i rolami"]
        PU08["PU-08: Zarządzanie kategoriami"]
    end

    Z --> PU01 & WF03 & WF14 & PU02 & PU03 & WF13 & PU05
    P --> PU01 & WF03 & WF14 & PU03 & WF13 & PU05 & PU04 & PU06
    A --> PU01 & WF03 & WF14 & PU07 & PU08
```

---

## 2. Diagram związków encji (ERD)

Plik: [diagram-erd.svg](diagramy/diagram-erd.svg)

Przedstawia model relacyjny w SQL Server (EF Core 10 + ASP.NET Core Identity):
- **ApplicationUser (`AspNetUsers`)** — rozszerza `IdentityUser` o `DisplayName` (2–80 znaków) i `IsActive`.
- **AspNetRoles / AspNetUserRoles** — przypisanie ról (`Zgłaszający`, `Pracownik helpdesku`, `Administrator`), z możliwością łączenia.
- **Category (`Categories`)** — unikalna `Name` (2–60 znaków) oraz `IsActive` (dezaktywacja zamiast usuwania).
- **Ticket (`Tickets`)** — kluczowe pola procesu, relacje `CreatedById` (wymagana) i `AssignedToId` (opcjonalna), daty UTC oraz token współbieżności `RowVersion`.
- **Comment (`Comments`)** — przypisany do jednego zgłoszenia i jednego autora, treść 1–2000 znaków.

Wszystkie klucze obce chronią historię (`DeleteBehavior.Restrict`).

```mermaid
erDiagram
    AspNetRoles ||--o{ AspNetUserRoles : "przypisuje"
    ApplicationUser ||--o{ AspNetUserRoles : "posiada"
    Category ||--o{ Ticket : "klasyfikuje (Restrict)"
    ApplicationUser ||--o{ Ticket : "tworzy / CreatedById (Restrict)"
    ApplicationUser |o--o{ Ticket : "obsługuje / AssignedToId (Restrict)"
    Ticket ||--o{ Comment : "zawiera (Restrict)"
    ApplicationUser ||--o{ Comment : "pisze / AuthorId (Restrict)"

    ApplicationUser {
        nvarchar450 Id PK
        nvarchar256 Email UK
        nvarchar80 DisplayName
        bit IsActive
    }
    Category {
        int Id PK
        nvarchar60 Name UK
        bit IsActive
    }
    Ticket {
        int Id PK
        nvarchar150 Title
        nvarcharMax Description
        int CategoryId FK
        int Priority
        int Status
        nvarchar450 CreatedById FK
        nvarchar450 AssignedToId FK
        datetimeoffset CreatedAt
        datetimeoffset UpdatedAt
        datetimeoffset ResolvedAt
        nvarcharMax Resolution
        rowversion RowVersion
    }
    Comment {
        int Id PK
        int TicketId FK
        nvarchar450 AuthorId FK
        nvarchar2000 Body
        datetimeoffset CreatedAt
    }
```

---

## 3. Diagram sekwencji (UML) — główny proces obsługi zgłoszenia

Plik: [diagram-sekwencji-procesu.svg](diagramy/diagram-sekwencji-procesu.svg)

Obrazuje przepływ komunikatów w czasie dla pełnego cyklu: `PU-02` (utworzenie) → `PU-04` (atomowe przejęcie z `RowVersion`) → `PU-05` (komentarz w otwartym zgłoszeniu) → `PU-06` (rozwiązanie i zamknięcie możliwości komentowania).
