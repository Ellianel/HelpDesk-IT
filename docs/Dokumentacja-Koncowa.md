# Dokumentacja projektu — HelpDesk IT

**Uczelnia:** Szkoła Wyższa im. Pawła Włodkowica w Płocku  
**Kierunek:** Informatyka  
**Przedmiot:** Programowanie aplikacji internetowych  
**Temat projektu:** *Projekt i implementacja aplikacji internetowej do obsługi zgłoszeń informatycznych w małej organizacji (HelpDesk IT)*  
**Autorzy:**  
- Michał Niekłań *(nr albumu: 52512)*  
- Marcin Szychta *(nr albumu: 54421)*  
**Repozytorium GitHub:** https://github.com/Ellianel/HelpDesk-IT  
**Wersja aplikacji:** `v1.0.0`  
**Miejsce i rok:** Płock, 2026

---

## Streszczenie

Celem projektu było zaprojektowanie, zaimplementowanie i przetestowanie aplikacji internetowej **HelpDesk IT** wspierającej obsługę zgłoszeń informatycznych w małej organizacji. Aplikacja powstała w technologii **ASP.NET Core MVC (.NET 10)** z wykorzystaniem **Entity Framework Core 10**, **SQL Server** oraz **ASP.NET Core Identity** [1, 2, 3]. Obsługuje trzy łączalne role (`Zgłaszający`, `Pracownik helpdesku`, `Administrator`), pełny cykl życia zgłoszenia (`Nowe → W realizacji → Rozwiązane`) z kontrolą współbieżności `RowVersion`, komunikację w komentarzach, zarządzanie słownikiem kategorii oraz administrację kontami z ochroną ostatniego administratora i opiekuna otwartych spraw. Projekt od początku posiada potok CI w GitHub Actions (przywracanie pakietów w trybie `--locked-mode`, budowa, 19 testów automatycznych, budowa obrazu kontenera) oraz konfigurację `Dockerfile` (użytkownik non-root) i `docker-compose.yml` z SQL Server dla Linux, co przygotowuje aplikację jako obiekt badań w planowanej pracy inżynierskiej z obszaru DevSecOps.

### Podział prac w zespole
- **Michał Niekłań:** analiza wymagań, architektura, model danych i migracje, logika biznesowa i kontrolery MVC, konteneryzacja Docker, konfiguracja CI/CD (GitHub Actions), testy automatyczne xUnit oraz weryfikacja wydajności i kopii zapasowej.
- **Marcin Szychta:** przegląd dokumentacji i makiet, uruchomienie aplikacji w środowisku lokalnym i kontenerowym, testy funkcjonalne interfejsu użytkownika (desktop, widok mobilny `360 px` oraz tryb wysokiego kontrastu), wykonanie zrzutów ekranu do dokumentacji (Rysunki 5–10) oraz aktualizacja dokumentacji końcowej w repozytorium GitHub.

### Informacja o wykorzystaniu narzędzi AI
W trakcie prac projektowych wykorzystano asystenta AI jako narzędzie wspierające przy analizie wymagań, redakcji dokumentacji, generowaniu kodu szkieletowego widoków i testów oraz weryfikacji konfiguracji Docker/CI. Każdy fragment kodu, konfiguracji i dokumentacji został sprawdzony, przetestowany (19/19 testów automatycznych, weryfikacja CI oraz uruchomienie w Docker Compose) i przyjęty na odpowiedzialność autorów projektu.

---

## 1. Geneza, cel i analiza zadania

Pełna analiza problemu, wizja systemu, kryteria sukcesu (`KS-01`–`KS-06`), porównanie rozwiązań konkurencyjnych (GLPI, Zammad), macierz ról, wymagania funkcjonalne (`WF-01`–`WF-15`), niefunkcjonalne (`WN-01`–`WN-13`), wytyczne dostępności (`DA-01`–`DA-10`) oraz przypadki użycia (`PU-01`–`PU-08`) zostały szczegółowo opracowane w dokumencie bazowym [Specyfikacja-HelpDesk.md](Specyfikacja-HelpDesk.md).

**Wizja systemu:** System **HelpDesk IT** jest aplikacją internetową klasy Service Desk w modelu wewnętrznym dla małej organizacji, przeznaczoną dla pracowników zgłaszających problemy, zespołu wsparcia IT oraz administratora kont, odpowiedzialną za rejestrowanie zgłoszeń, śledzenie statusu, komunikację w komentarzach i dokumentowanie rozwiązań.

### 1.1. Scenariusz główny użycia aplikacji
1. **Konfiguracja początkowa (Administrator):** administrator loguje się na konto startowe (`/Account/Login`), zakłada konta pracownikom z odpowiednimi rolami (`/Users`) oraz weryfikuje słownik aktywnych kategorii zgłoszeń (`/Categories`: *Sprzęt*, *Sieć i VPN*, *Oprogramowanie*, *Konta i dostępy*).
2. **Rejestracja problemu (Zgłaszający):** pracownik firmy loguje się do systemu, widzi na pulpicie (`/Dashboard`) liczniki wyłącznie własnych zgłoszeń, otwiera formularz `/Tickets/Create`, wybiera kategorię i priorytet (`Niski`, `Średni`, `Wysoki`) i wysyła zgłoszenie. System nadaje status `Nowe` oraz przypisuje autora z sesji.
3. **Izolacja danych:** zgłaszający może przeglądać i wyszukiwać wyłącznie własne zgłoszenia (`/Tickets`); próba ręcznego wpisania adresu URL z numerem cudzego zgłoszenia kończy się odpowiedzią `HTTP 404 NotFound`.
4. **Podjęcie obsługi i komunikacja (Pracownik helpdesku):** pracownik wsparcia IT loguje się, na pulpicie widzi statystyki wszystkich spraw organizacji, wybiera nowe zgłoszenie na liście `/Tickets` i klika „Przejmij zgłoszenie” (`/Tickets/Details/{id}`). Zgłoszenie atomowo (z kontrolą współbieżności `RowVersion`) przechodzi w stan `W realizacji` i otrzymuje opiekuna. Zgłaszający i pracownik wymieniają ustalenia w komentarzach.
5. **Zamknięcie zgłoszenia:** po usunięciu usterki przypisany opiekun wpisuje opis rozwiązania (min. 10 znaków) i zamyka sprawę — status zmienia się na `Rozwiązane`, zapisywany jest znacznik czasu `ResolvedAt`, a możliwość dodawania kolejnych komentarzy zostaje zablokowana.

### 1.2. Role użytkowników i macierz uprawnień
System obsługuje **trzy łączalne role** (jedno konto może posiadać np. jednocześnie rolę `Pracownik helpdesku` i `Zgłaszający`). Samodzielna rejestracja jest celowo wyłączona — konta zakłada wyłącznie Administrator.

| Rola systemowa | Nazwa w kodzie (`AppRoles`) | Zakres uprawnień | Ograniczenia bezpieczeństwa |
| --- | --- | --- | --- |
| **Zgłaszający** | `Requester` | Pulpit własnych spraw (`/Dashboard`), tworzenie zgłoszeń (`/Tickets/Create`), przegląd/filtrowanie własnych spraw, komentarze w otwartych własnych sprawach, zmiana własnego hasła (`/Account/Manage`). | Brak dostępu do cudzych zgłoszeń (`404`), brak możliwości przejmowania i rozwiązywania spraw. |
| **Pracownik helpdesku** | `Agent` | Pulpit całej organizacji (`/Dashboard`), przegląd/filtrowanie wszystkich zgłoszeń, przejmowanie spraw `Nowe` (`RowVersion`), komentowanie otwartych spraw, rozwiązywanie przypisanych sobie spraw, zmiana hasła. | Nie może rozwiązać sprawy przypisanej do innego pracownika ani przeskoczyć ze stanu `Nowe` wprost do `Rozwiązane`. |
| **Administrator** | `Admin` | Panel administracyjny (`/Admin`), zakładanie/edycja/dezaktywacja kont i przypisywanie ról (`/Users`), zarządzanie słownikiem kategorii (`/Categories`), zmiana własnego hasła. | Czysty Administrator **nie ma dostępu do `/Tickets`**; nie może dezaktywować ostatniego aktywnego administratora ani odebrać roli `Agent` opiekunowi otwartych spraw. |

*Tabela 1. Role użytkowników i zakres ich uprawnień w aplikacji HelpDesk IT.*

### 1.3. Wymagania ogólne i grupa docelowa
Aplikacja obsługuje jedną organizację, ma polskojęzyczny interfejs i działa w przeglądarce na komputerze oraz telefonie. Dane przechowuje w SQL Server. Bez logowania dostępne są tylko ekran logowania i informacje o aplikacji (`/Home/Info`). Wersja zaliczeniowa jest demonstracją lokalną na danych fikcyjnych, uruchamianą z Visual Studio (LocalDB) albo w Docker Compose.

Grupy docelowe przyjęto jako założenie projektowe (bez badań z użytkownikami):
- **Pracownicy organizacji** chcą szybko zgłosić problem i sprawdzić postęp; znają podstawy obsługi przeglądarki. Dlatego formularz jest krótki, a lista pokazuje tylko ich sprawy i zrozumiałe statusy.
- **Pracownicy helpdesku** obsługują wiele spraw naraz i potrzebują jasnego podziału odpowiedzialności. Mają wyszukiwanie, filtry, stronicowanie i przypisanie opiekuna.
- **Administrator** utrzymuje konta, role i kategorie w osobnym panelu, z ochroną przed odebraniem uprawnień ostatniemu administratorowi.
- **Osoby korzystające z klawiatury, powiększenia tekstu i czytnika ekranu** są uwzględnione w wymaganiach dostępności (rozdział 1.6).

### 1.4. Rozwiązania konkurencyjne
Na rynku działają dojrzałe systemy klasy Service Desk. Porównano dwa popularne rozwiązania open source na podstawie ich oficjalnych opisów funkcji [13, 14]:
- **GLPI** łączy obsługę zgłoszeń z inwentaryzacją sprzętu i oprogramowania oraz zarządzaniem zasobami IT.
- **Zammad** skupia się na komunikacji z użytkownikami: wiele kanałów kontaktu, baza wiedzy, historia zmian i integracje przez API.
- **HelpDesk IT** realizuje tylko podstawowy proces jednej organizacji: zgłoszenie, przejęcie, komentarze, rozwiązanie, kategorie i role.

Własna aplikacja nie ma przewagi funkcjonalnej ani kosztowej nad tymi produktami. Uzasadnieniem jest cel dydaktyczny: ograniczony, jawnie zdefiniowany proces, który można w całości zaprojektować, zaimplementować i przetestować, a następnie wykorzystać jako obiekt badań w pracy inżynierskiej.

### 1.5. Wymagania funkcjonalne i niefunkcjonalne
Pełne tabele z kryteriami odbioru (`WF-01`–`WF-15`, `WN-01`–`WN-13`) zawiera specyfikacja projektu ([Specyfikacja-HelpDesk.md](Specyfikacja-HelpDesk.md)). Najważniejsze wymagania funkcjonalne:
- **Konta (`WF-01`–`WF-03`):** logowanie i wylogowanie, zakładanie kont i nadawanie ról wyłącznie przez administratora, dezaktywacja konta działająca także w otwartej sesji, zmiana własnego hasła.
- **Zgłoszenia (`WF-04`–`WF-07`):** formularz z tytułem, opisem, aktywną kategorią i priorytetem; lista z wyszukiwaniem po tytule lub numerze, filtrami statusu, priorytetu i kategorii oraz stronicowaniem po 20 pozycji; szczegóły widoczne tylko dla uprawnionych.
- **Proces obsługi (`WF-08`–`WF-11`):** komentarze, przejęcie sprawy z kontrolą współbieżności, rozwiązanie wyłącznie przez przypisanego opiekuna, brak możliwości ominięcia przejść statusu.
- **Administracja i pozostałe (`WF-12`–`WF-15`):** słownik kategorii z dezaktywacją, pulpit z licznikami zależnymi od roli, przełączniki dostępności, migracje i dane startowe bez duplikatów.

Najważniejsze wymagania niefunkcjonalne:
- **Bezpieczeństwo (`WN-02`–`WN-04`, `WN-11`, `WN-12`):** autoryzacja po stronie serwera dla każdego obiektu, tokeny anty-CSRF, brak `Html.Raw` dla danych użytkownika, zapytania wyłącznie przez LINQ, sekrety poza repozytorium, logi zdarzeń bezpieczeństwa bez haseł.
- **Trwałość i odtwarzalność (`WN-05`, `WN-09`):** klucze obce, kontrola konfliktów aktualizacji, opisane uruchomienie oraz próba kopii zapasowej z odtworzeniem.
- **Interfejs i wydajność (`WN-07`, `WN-08`):** ekrany sprawdzone przy szerokości 360, 768 i 1440 px oraz powiększeniu 200%; mediana czasu odpowiedzi listy i szczegółów do 1 s przy 1000 zgłoszeń.
- **Technologia i powtarzalna budowa (`WN-01`, `WN-13`):** .NET 10 z wersją SDK przypiętą w `global.json`, centralnie zarządzane i zamrożone wersje pakietów, potok CI, który przy każdym pushu buduje aplikację, uruchamia testy i tworzy obraz kontenera.

### 1.6. Wymagania prawne, interfejsu i dostępności
- **Dostępność cyfrowa:** celem jest zgodność z WCAG 2.2 na poziomie AA [9] zgodnie z zarządzeniem Rektora w sprawie dostępności cyfrowej [10]. Wymagania `DA-01`–`DA-10` obejmują pełną obsługę klawiaturą z widocznym fokusem, etykiety pól i tekstowe komunikaty błędów, statusy nieoparte wyłącznie na kolorze, kontrast tekstu co najmniej 4,5:1, działanie przy powiększeniu 200% i szerokości 320 px, odnośnik „Przejdź do treści głównej”, przełączniki kontrastu i wielkości tekstu oraz odnośnik do deklaracji dostępności w stopce.
- **Deklaracja dostępności:** wersja demonstracyjna nie jest wdrażana produkcyjnie, dlatego deklaracja na ekranie `E-09` ma charakter wzorcowy i nie jest deklaracją zgodności z ustawą o dostępności cyfrowej [12].
- **Dane i pliki cookie:** demonstracja używa wyłącznie danych fikcyjnych. Aplikacja zapisuje tylko niezbędne pliki cookie (sesja logowania i token anty-CSRF), a preferencje dostępności przechowuje w przeglądarce (`localStorage`). Formularz zgłoszenia ostrzega przed wpisywaniem haseł. Przed realnym wdrożeniem trzeba ustalić administratora danych i okresy przechowywania zgodnie z RODO.
- **Interfejs:** język polski, tytuły stron w formacie „Nazwa ekranu – HelpDesk IT”, odnośniki zrozumiałe poza kontekstem i responsywny układ, w którym lista zgłoszeń na wąskim ekranie zamienia się w karty.

---

## 2. Diagramy projektu i prototypy interfejsu

Projekt struktury statycznej, dynamicznej oraz interfejsu użytkownika (opracowany zgodnie z dobrymi praktykami użyteczności i dostępności [4, 5, 9, 10]) znajduje się w dedykowanych opracowaniach:

- **Rysunek 1.** Diagram przypadków użycia UML — [diagram-przypadkow-uzycia.svg](diagramy/diagram-przypadkow-uzycia.svg) (opis w [Diagramy.md](Diagramy.md)).
- **Rysunek 2.** Diagram związków encji (ERD) — [diagram-erd.svg](diagramy/diagram-erd.svg) (opis w [Diagramy.md](Diagramy.md)).
- **Rysunek 3.** Diagram sekwencji UML głównego cyklu życia zgłoszenia — [diagram-sekwencji-procesu.svg](diagramy/diagram-sekwencji-procesu.svg).
- **Rysunek 4.** Interaktywne makiety kluczowych ekranów (`E-02`–`E-05` + widok mobilny `360 px` z przełącznikami kontrastu, większego tekstu, fokusu i stanów błędów) — [makiety-helpdesk.html](makiety/makiety-helpdesk.html) oraz wytyczne UI w [Makiety.md](Makiety.md).

---

## 3. Realizacja zadania projektowego

### 3.1. Wykorzystane technologie i narzędzia

| Warstwa | Technologia / narzędzie | Rola w projekcie |
| --- | --- | --- |
| Środowisko uruchomieniowe | .NET 10 (`global.json`: `10.0.404`) [1, 7] | Stabilna platforma LTS, spójna kompilacja lokalnie i w CI |
| Framework webowy | ASP.NET Core MVC + Razor [1, 2] | Architektura Model–View–Controller, silnie typowane ViewModele |
| Warstwa dostępu do danych | Entity Framework Core 10 + SQL Server [3, 8] | Mapowanie ORM, migracje Code-First, token współbieżności `rowversion` |
| Uwierzytelnianie i role | ASP.NET Core Identity [2, 6] | Bezpieczne skróty haseł, blokady prób logowania, role i sesje cookie |
| Interfejs użytkownika | Semantyczny HTML5, CSS3 (WCAG 2.2 AA), JS [4, 9] | Responsywność (`360`/`768`/`1440 px`), tryb wysokiego kontrastu i `A+` |
| Konteneryzacja | Docker (multi-stage, non-root `app`) + Docker Compose | Odtwarzalne uruchomienie aplikacji z SQL Server 2022 Linux |
| Testy i CI | xUnit, `WebApplicationFactory`, GitHub Actions [7] | 19 testów integracyjnych, przywracanie `--locked-mode`, budowa obrazu |

*Tabela 2. Zestawienie wykorzystanych technologii i narzędzi w aplikacji HelpDesk IT.*

---

### 3.2. Model danych, walidacja i migracja (`WF-15`, `WN-05`)

Model danych odwzorowuje diagram ERD (Rysunek 2) w czterech encjach domenowych (`ApplicationUser`, `Category`, `Ticket`, `Comment`) powiązanych ze standardowymi tabelami ASP.NET Core Identity. Kluczowe decyzje projektowe:
- wszystkie relacje kluczy obcych mają ustawione `DeleteBehavior.Restrict` — konta i kategorie są wyłącznie dezaktywowane flagą `IsActive`, co chroni historię zgłoszeń;
- unikalność nazw kategorii jest wymuszana zarówno po stronie aplikacji, jak i indeksem unikalnym na kolumnie `NormalizedName`;
- encja `Ticket` przechowuje znaczniki czasu w UTC (prezentowane w strefie `Europe/Warsaw`) oraz pole `RowVersion` (`[Timestamp]`) do wykrywania konfliktów równoczesnego zapisu [3, 8].

**Listing 1.** Definicja encji zgłoszenia `Ticket` z walidacją atrybutową i polem `RowVersion` (`src/HelpDesk.Web/Models/Ticket.cs`):
```csharp
public class Ticket
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tytuł zgłoszenia jest wymagany.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Tytuł musi mieć od 5 do 150 znaków.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis problemu jest wymagany.")]
    [StringLength(5000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od 10 do 5000 znaków.")]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.New;

    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;
    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }

    [StringLength(5000, MinimumLength = 10)]
    public string? Resolution { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
```

| Klasa modelu (`src/HelpDesk.Web/Models/`) | Dziedziczenie / tabela | Kluczowe pola i atrybuty walidacji | Relacje i ograniczenia EF Core |
| --- | --- | --- | --- |
| **`ApplicationUser`** | `: IdentityUser` (`AspNetUsers`) | `DisplayName`: `[Required]`, `[StringLength(80, MinimumLength = 2)]`; `IsActive`: `bool` (domyślnie `true`); unikalny `Email` (Identity); polityka hasła: min. 8 zn., małe/wielkie litery, cyfra, znak specjalny | Kolekcje `CreatedTickets`, `AssignedTickets`, `Comments`; konta wyłącznie dezaktywowane (`IsActive = false`) |
| **`Category`** | `Categories` | `Name`: `[Required]`, `[StringLength(60, MinimumLength = 2)]`; `NormalizedName`: `[Required]`, `[StringLength(60)]` (`Trim().ToUpperInvariant()`); `IsActive`: `bool` (domyślnie `true`) | Unikalny indeks na `NormalizedName`; `1:N` z `Ticket` (`DeleteBehavior.Restrict`) |
| **`Ticket`** | `Tickets` | `Title`: `[Required]`, `[StringLength(150, MinimumLength = 5)]`; `Description`: `[Required]`, `[StringLength(5000, MinimumLength = 10)]`; `Resolution`: `[StringLength(5000, MinimumLength = 10)]`; `Priority` (`Low`/`Medium`/`High`); `Status` (`New`/`InProgress`/`Resolved`); `RowVersion`: `[Timestamp]` | FK do `Category`, `CreatedBy`, `AssignedTo` (`DeleteBehavior.Restrict`); indeksy na `Status`, `CreatedById`, `AssignedToId`, `CreatedAt` |
| **`Comment`** | `Comments` | `TicketId`: `[Required]`; `AuthorId`: `[Required]`; `Body`: `[Required]`, `[StringLength(2000, MinimumLength = 1)]`; `CreatedAt`: `DateTimeOffset` (UTC) | FK do `Ticket` i `Author` (`DeleteBehavior.Restrict`); indeks złożony `(TicketId, CreatedAt)` |

*Tabela 3. Zestawienie klas modelu danych i reguł walidacji w aplikacji HelpDesk IT.*

#### 3.2.1. Migracja bazy danych (`InitialSchema`) i inicjalizacja danych (`DbInitializer`)
Schemat bazy danych powstaje w podejściu **Code-First** z migracji `Data/Migrations/20261129164253_InitialSchema.cs` wygenerowanej na podstawie `ApplicationDbContext` (z wykorzystaniem `DesignTimeDbContextFactory`). Migracja tworzy komplet tabel ASP.NET Core Identity (`AspNetUsers` rozszerzoną o kolumny `DisplayName` i `IsActive`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`) oraz tabele domenowe `Categories`, `Tickets` (z kolumną współbieżności `rowversion`) i `Comments` wraz ze wszystkimi kluczami obcymi `Restrict` oraz indeksami wydajnościowymi.

Zastosowanie migracji odbywa się dwojako:
- **lokalnie (SQL Server LocalDB):** poleceniem `dotnet ef database update --project src/HelpDesk.Web` (lub `Update-Database` w Konsoli menedżera pakietów Visual Studio),
- **w kontenerach (Docker Compose + SQL Server 2022 Linux):** automatycznie przy starcie aplikacji dzięki fladze `Database:AutoMigrate = true` (`await db.Database.MigrateAsync()`).

Po utworzeniu schematu uruchamiana jest idempotentna klasa `DbInitializer`, która bez duplikowania rekordów zakłada 3 role (`Admin`, `Agent`, `Requester`), 4 domyślne kategorie oraz opcjonalne konta i zgłoszenia demonstracyjne, pobierając hasła wyłącznie spoza repozytorium (`user-secrets` lub zmienne środowiskowe `.env`).

#### 3.2.2. Zestawienie kontrolerów MVC, serwisów i widoków Razor
Warstwa prezentacji opiera się na wspólnym szablonie `Views/Shared/_Layout.cshtml` (menu kontekstowe zależne od roli, skip-link i pasek dostępności `Kontrast` / `A+` / `Domyślne` obsługiwany przez `wwwroot/js/accessibility.js` i `wwwroot/css/site.css`), plikach `_ViewStart.cshtml` i `_ViewImports.cshtml` (Tag Helpers) oraz dedykowanych **ViewModelach** w `ViewModels/` chroniących przed over-postingiem. Złożoną logikę domenową wydzielono z kontrolerów do serwisów `TicketWorkflowService` i `UserManagementService`.

| Kontroler (`Controllers/`) | Trasy / akcje główne | Wymagana rola | Powiązane widoki Razor (`Views/`) | Odpowiedzialność |
| --- | --- | --- | --- | --- |
| **`AccountController`** | `/Account/Login`, `Logout`, `Manage`, `AccessDenied` | Anonimowy / zalogowany | `Account/Login.cshtml`, `Manage.cshtml`, `AccessDenied.cshtml` | Uwierzytelnianie cookie, blokada po 5 błędach, bezpieczny `ReturnUrl`, zmiana własnego hasła (`E-01`, `E-08`). |
| **`DashboardController`** | `/Dashboard` (`Index`) | `Requester` lub `Agent` | `Dashboard/Index.cshtml` | Pulpit z licznikami statusów (`Nowe`, `W realizacji`, `Rozwiązane`) dopasowanymi do zakresu roli (`E-02`). |
| **`TicketsController`** | `/Tickets` (`Index`, `Create`, `Details`, `Claim`, `AddComment`, `Resolve`) | `Requester` lub `Agent` | `Tickets/Index.cshtml`, `Create.cshtml`, `Details.cshtml` | Lista z filtrami/paginacją/kartami mobile, tworzenie PRG, izolacja `404`, delegacja akcji cyklu życia do `TicketWorkflowService` (`E-03`–`E-05`). |
| **`AdminController`** | `/Admin` (`Index`) | `Admin` | `Admin/Index.cshtml` | Ekran startowy panelu administratora z odnośnikami do modułów kont i kategorii. |
| **`UsersController`** | `/Users` (`Index`, `Create`, `Edit`) | `Admin` | `Users/Index.cshtml`, `Create.cshtml`, `Edit.cshtml` | Zakładanie, edycja, role i dezaktywacja kont poprzez `UserManagementService` (`E-06`). |
| **`CategoriesController`** | `/Categories` (`Index`, `Create`, `Edit`, `ToggleActive`) | `Admin` | `Categories/Index.cshtml`, `Edit.cshtml` | Zarządzanie słownikiem kategorii, normalizacja nazw i dezaktywacja bez usuwania (`E-07`). |
| **`HomeController`** | `/`, `/Home/Info`, `/Home/Error` | Anonimowy / zalogowany | `Home/Info.cshtml`, `Error.cshtml` | Przekierowanie startowe wg roli, deklaracja dostępności WCAG i cookies (`E-09`), bezpieczna strona błędów. |

*Tabela 4. Zestawienie kontrolerów ASP.NET Core MVC, widoków Razor i uprawnień w aplikacji HelpDesk IT.*

---

### 3.3. Funkcja 1: Uwierzytelnianie, natychmiastowe wygaszanie dezaktywowanych kont i `/health` (`WF-01`, `WF-02`, `WN-03`, `WN-04`, `WN-11`)

Konfiguracja w `Program.cs` wymusza silną politykę haseł (min. 8 znaków, małe/wielkie litery, cyfra, znak specjalny), blokadę po 5 błędnych próbach (15 minut), globalną walidację tokena anty-CSRF (`AutoValidateAntiforgeryTokenAttribute`) oraz natychmiastowe odrzucenie sesji konta dezaktywowanego przez administratora w zdarzeniu `OnValidatePrincipal` [2, 6, 11]. Endpoint `/health` weryfikuje połączenie z SQL Server i zwraca wersję aplikacji oraz identyfikator commita.

**Listing 2.** Konfiguracja sesji cookie (wygaszanie nieaktywnego konta), anty-CSRF i endpoint `/health` (`src/HelpDesk.Web/Program.cs`):
```csharp
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "HelpDesk.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events = new CookieAuthenticationEvents
    {
        OnValidatePrincipal = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            var userManager = context.HttpContext.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId);
            if (user is null || !user.IsActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }
        }
    };
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
```

![Ekran logowania z komunikatem walidacji](zrzuty/rys05-logowanie.png)

*Rysunek 5. Ekran logowania `E-01` z walidacją formularza (odpowiedź JSON endpointu `/health` przedstawiono w rozdziale 5 / `Raport-Testow.md`).*

---

### 3.4. Funkcja 2: Tworzenie, filtrowanie i izolacja zgłoszeń (`WF-04`–`WF-07`, `WN-02`, `WN-03`)

`TicketsController` dopuszcza wyłącznie role `Zgłaszający` oraz `Pracownik helpdesku` — sama rola `Administrator` nie daje wglądu w treść zgłoszeń. Na liście (`Index`) zapytanie LINQ w pierwszej kolejności ogranicza widoczność do `CreatedById == userId` dla zgłaszającego, dzięki czemu wyszukiwanie i filtry nie mogą ominąć izolacji uprawnień. W akcji `Details` próba podania cudzego ID przez zgłaszającego zwraca `HTTP 404 NotFound` bez ujawniania istnienia rekordu [11]. Tworzenie sprawy (`Create`) przyjmuje dedykowany `CreateTicketViewModel` bez pól autora/statusu (ochrona przed over-postingiem), sprawdza aktywność kategorii i stosuje wzorzec Post-Redirect-Get.

**Listing 3.** Izolacja uprawnień w liście zgłoszeń i ochrona szczegółów przed nieuprawnionym odczytem (`src/HelpDesk.Web/Controllers/TicketsController.cs`):
```csharp
IQueryable<Ticket> query = db.Tickets.AsNoTracking();
if (!isAgent)
{
    query = query.Where(t => t.CreatedById == userId);
}

var trimmedQuery = q?.Trim();
if (!string.IsNullOrWhiteSpace(trimmedQuery))
{
    var idCandidate = trimmedQuery.TrimStart('#');
    if (int.TryParse(idCandidate, out var ticketNumber))
        query = query.Where(t => t.Id == ticketNumber || t.Title.Contains(trimmedQuery));
    else
        query = query.Where(t => t.Title.Contains(trimmedQuery));
}
```

![Pulpit z licznikami – widok na komputerze](zrzuty/rys06-pulpit.png)

![Pulpit – widok mobilny 360 px](zrzuty/rys06b-pulpit-mobile.png)

*Rysunek 6. Ekran `E-02` (Pulpit z licznikami) oraz `E-03` (Lista zgłoszeń z filtrami na desktopie i w układzie kart mobilnych `360 px`).*

![Formularz nowego zgłoszenia](zrzuty/rys07-nowe-zgloszenie.png)

*Rysunek 7. Ekran `E-04` (Formularz nowego zgłoszenia z ostrzeżeniem o hasłach i walidacją).*

---

### 3.5. Funkcja 3: Cykl życia zgłoszenia z kontrolą współbieżności `RowVersion` (`WF-08`–`WF-11`, `WN-05`, `WN-12`)

Logika zmiany stanów (`Nowe → W realizacji → Rozwiązane`) oraz dodawania komentarzy została wydzielona do serwisu `TicketWorkflowService`. Dzięki temu jest niezależna od warstwy HTTP i w pełni testowalna. Przejęcie (`ClaimTicketAsync`) i rozwiązanie (`ResolveTicketAsync`) porównują i przekazują `OriginalValue` kolumny `RowVersion` — równoczesna modyfikacja powoduje wyjątek `DbUpdateConcurrencyException` i bezpieczny komunikat bez nadpisania danych. Zapis komentarza dodatkowo weryfikuje stan sprawy w tej samej transakcji zapisu.

**Listing 4.** Atomowe przejęcie zgłoszenia z ochroną współbieżności `RowVersion` i logowaniem zdarzenia (`src/HelpDesk.Web/Services/TicketWorkflowService.cs`):
```csharp
if (ticket.Status != TicketStatus.New || ticket.AssignedToId is not null)
{
    return new TicketWorkflowResult(
        WorkflowOutcome.InvalidState,
        "Zgłoszenie zostało już przejęte lub zakończone.");
}

db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = expectedRowVersion;
ticket.AssignedToId = agentUserId;
ticket.Status = TicketStatus.InProgress;
ticket.UpdatedAt = DateTimeOffset.UtcNow;

try
{
    await db.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateConcurrencyException)
{
    return new TicketWorkflowResult(
        WorkflowOutcome.ConcurrencyConflict,
        "Zgłoszenie zostało w międzyczasie przejęte przez inną osobę. Odświeżono aktualny stan.");
}
```

![Szczegóły zgłoszenia z komentarzami i rozwiązaniem](zrzuty/rys08-szczegoly-zgloszenia.png)

*Rysunek 8. Ekran `E-05` (Szczegóły zgłoszenia: przejęcie, historia komentarzy oraz formularz rozwiązania sprawy).*

---

### 3.6. Funkcja 4: Panel administracyjny kont, ról, kategorii oraz profil użytkownika (`WF-02`, `WF-03`, `WF-12`)

Moduł administracyjny obejmuje zarządzanie kategoriami (`CategoriesController`, `E-07`) oraz kontami i rolami (`UsersController` + `UserManagementService`, `E-06`). Lista kont nigdy nie udostępnia haseł ani ich skrótów. Serwis blokuje dwie krytyczne operacje naruszające integralność procesu:
1. dezaktywację lub odebranie roli `Administrator` ostatniemu aktywnemu administratorowi;
2. dezaktywację lub odebranie roli `Pracownik helpdesku` osobie posiadającej nierozwiązane przypisane zgłoszenia.

**Listing 5.** Ochrona ostatniego administratora i opiekuna z otwartymi sprawami (`src/HelpDesk.Web/Services/UserManagementService.cs`):
```csharp
if (user.IsActive && currentlyAdmin && (!desiredActive || !willBeAdmin))
{
    var adminsInRole = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
    if (adminsInRole.Count(a => a.IsActive && a.Id != user.Id) == 0)
        return UserManagementResult.Fail(
            "Nie można dezaktywować ani pozbawić roli ostatniego aktywnego administratora.");
}

if (currentlyAgent && (!desiredActive || !willBeAgent))
{
    var hasOpenAssignedTickets = await db.Tickets.AsNoTracking()
        .AnyAsync(t => t.AssignedToId == user.Id && t.Status != TicketStatus.Resolved, cancellationToken);
    if (hasOpenAssignedTickets)
        return UserManagementResult.Fail(
            "Nie można dezaktywować pracownika ani odebrać mu roli „Pracownik helpdesku”, " +
            "dopóki ma nierozwiązane przypisane zgłoszenia.");
}
```

Użytkownik każdej roli może samodzielnie zmienić hasło na ekranie `E-08` (`AccountController.Manage`), co wymaga podania poprawnego bieżącego hasła i spełnienia polityki złożoności.

![Zarządzanie kontami i rolami](zrzuty/rys09-admin-konta.png)

![Zarządzanie kategoriami](zrzuty/rys09b-admin-kategorie.png)

*Rysunek 9. Ekrany `E-06` (Lista i edycja kont z ostrzeżeniem o otwartych sprawach) oraz `E-07` (Słownik kategorii).*

![Moje konto – zmiana hasła](zrzuty/rys10-moje-konto.png)

![Informacje o aplikacji w trybie wysokiego kontrastu](zrzuty/rys10b-informacje-kontrast.png)

*Rysunek 10. Ekran `E-08` (Moje konto — zmiana hasła) oraz `E-09` (Informacje, deklaracja dostępności i tryb Wysokiego kontrastu).*

---

### 3.7. Konteneryzacja, powtarzalna budowa i ciągła integracja CI (`WN-11`, `WN-13`)

Aplikacja korzysta z centralnego zarządzania pakietami (`Directory.Packages.props`), plików blokad (`packages.lock.json`) oraz przypiętej wersji SDK (`global.json`). Podczas konfiguracji wykryto i wyeliminowano przez przypięcie tranzytywne ostrzeżenia podatności NuGet Audit w `SSH.NET` (aktualizacja do `2026.0.0`). Wieloetapowy `Dockerfile` buduje obraz z przypiętych obrazów bazowych .NET 10 i uruchamia proces jako użytkownik nieuprzywilejowany `USER app` (`uid=1654`).

**Listing 6.** Fragment wieloetapowego `Dockerfile` z trybem `--locked-mode` i użytkownikiem non-root (`Dockerfile`):
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/HelpDesk.Web/HelpDesk.Web.csproj src/HelpDesk.Web/packages.lock.json src/HelpDesk.Web/
RUN dotnet restore src/HelpDesk.Web/HelpDesk.Web.csproj --locked-mode
COPY src/HelpDesk.Web/ src/HelpDesk.Web/
RUN dotnet publish src/HelpDesk.Web/HelpDesk.Web.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15 AS runtime
WORKDIR /app
COPY --from=build --chown=app:app /app/publish ./
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "HelpDesk.Web.dll"]
```

![Przebieg potoku GitHub Actions CI](zrzuty/rys11-github-actions-run.png)

![Stan kontenerów Docker Compose, użytkownik non-root i /health](zrzuty/rys11b-docker-compose.png)

*Rysunek 11. Przebieg zielonego potoku GitHub Actions (`.github/workflows/ci.yml`) oraz stan kontenerów `docker compose ps`, proces non-root (`uid=1654`) i odpowiedź endpointu `/health`.*

---

## 4. Mapa aplikacji

```mermaid
flowchart TD
    E01["E-01: /Account/Login"] -->|Zgłaszający / Helpdesk| E02["E-02: /Dashboard"]
    E01 -->|Tylko Administrator| ADM["/Admin"]
    E02 -->|Liczniki Nowe/W realizacji/Rozwiązane| E03["E-03: /Tickets"]
    E02 --> E04["E-04: /Tickets/Create"]
    E03 --> E04
    E03 -->|Wybór sprawy| E05["E-05: /Tickets/Details/{id}"]
    E04 -->|POST-Redirect-GET| E05
    E05 -->|Claim / AddComment / Resolve| E05
    ADM --> E06["E-06: /Users (Create, Edit)"]
    ADM --> E07["E-07: /Categories (Create, Edit, ToggleActive)"]
    E02 -.-> E08["E-08: /Account/Manage"]
    ADM -.-> E08
    E01 -.-> E09["E-09: /Home/Info (Dostępność, cookies)"]
    E02 -.-> E09
    E01 -.-> HLTH["/health (JSON status bazy, wersja, commit)"]
```

*Rysunek 12. Mapa ekranów i przepływów nawigacyjnych aplikacji HelpDesk IT (`E-01` – `E-09`).*

---

## 5. Wyniki testów i weryfikacji

Szczegółowe wyniki wszystkich 19 scenariuszy testowych (`T-01`–`T-19`), w tym 19/19 zaliczonych testów automatycznych xUnit, testu kopii zapasowej i odtworzenia SQL Server (`0,062 s` / `0,030 s`, zgodność wierszy 1:1) oraz lokalnego pomiaru wydajności dla `1003` zgłoszeń (mediana `/Tickets`: `47,54 ms`, mediana `/Tickets/Details`: `22,88 ms` wobec celu `≤ 1000 ms`), zawiera załączony raport [Raport-Testow.md](Raport-Testow.md).

---

## 6. Podsumowanie i wnioski

Wszystkie wymagania obowiązkowe (`WF-01`–`WF-15`, `WN-01`–`WN-07`, `WN-09`, `WN-11`, `WN-13`, mechanizmy `DA-01`–`DA-10`) oraz dodatkowe (`WN-08`, kopia/odtworzenie `WN-09`, logi `WN-12`) zostały zaimplementowane i zweryfikowane. Aplikacja realizuje kompletny, odporny na typowe błędy (over-posting, XSS, brak anty-CSRF, równoczesne przejęcie sprawy, dostęp do cudzych zgłoszeń, dezaktywacja aktywnej sesji) proces obsługi zgłoszeń informatycznych.

### Kierunki dalszego rozwoju i powiązanie z pracą inżynierską
- **Rozszerzenia funkcjonalne:** powiadomienia e-mail, obsługa załączników ze skanowaniem typów MIME, przekazywanie zgłoszeń między pracownikami, SLA i baza wiedzy.
- **Zastosowanie w pracy inżynierskiej (DevSecOps):** wersja `v1.0.0` stanowi czystą wersję bazową (bez sekretów, z zablokowanymi zależnościami, non-root `Dockerfile`, LINQ i tokenami anty-CSRF), która w osobnych gałęziach badawczych posłuży do weryfikacji skuteczności automatycznych bramek bezpieczeństwa CI/CD (skanowanie sekretów, SAST, SCA, skanowanie obrazu i analiza Dockerfile).

---

## 7. Bibliografia i netografia

### Literatura książkowa
1. Freeman A., *Pro ASP.NET Core 7: Develop Cloud-Ready Web Applications Using MVC, Blazor, and Razor Pages*, 10th ed., Manning Publications, Shelter Island 2023.
2. Lock A., *ASP.NET Core in Action*, 3rd ed., Manning Publications, Shelter Island 2023.
3. Smith J. P., *Entity Framework Core in Action*, 2nd ed., Manning Publications, Shelter Island 2021.
4. Krug S., *Nie każ mi myśleć! O życiowym podejściu do funkcjonalności stron internetowych*, wyd. III, Helion, Gliwice 2014.
5. Martin R. C., *Czysta architektura. Struktura i design oprogramowania*, Helion, Gliwice 2018.
6. Price M. J., *C# 12 and .NET 8 – Modern Cross-Platform Development Fundamentals*, 8th ed., Packt Publishing, Birmingham 2023.

### Źródła internetowe i akty prawne
7. Microsoft Learn, *ASP.NET Core Documentation (.NET 10)*, https://learn.microsoft.com/aspnet/core/ (dostęp: 29.11.2026).
8. Microsoft Learn, *Entity Framework Core — Handling Concurrency Conflicts*, https://learn.microsoft.com/ef/core/saving/concurrency (dostęp: 29.11.2026).
9. W3C, *Web Content Accessibility Guidelines (WCAG) 2.2*, https://www.w3.org/TR/WCAG22/ (dostęp: 29.11.2026).
10. *Zarządzenie nr 14/2021 Rektora SWPW w Płocku z dnia 30.09.2021 r. w sprawie zasad zapewniania dostępności cyfrowej*, materiały przedmiotu.
11. OWASP Foundation, *OWASP Top Ten & Cheat Sheet Series (CSRF, XSS, Broken Access Control)*, https://cheatsheetseries.owasp.org/ (dostęp: 29.11.2026).
12. *Ustawa z dnia 4 kwietnia 2019 r. o dostępności cyfrowej stron internetowych i aplikacji mobilnych podmiotów publicznych* (tekst jedn. Dz.U. 2023 poz. 1440).
13. GLPI Project, *GLPI — Features*, https://www.glpi-project.org/en/features/ (dostęp: 08.11.2026).
14. Zammad, *Zammad — Product features*, https://zammad.com/en/product/features (dostęp: 08.11.2026).

---

## 8. Spisy tabel, rysunków i listingów kodu

### Spis tabel
- **Tabela 1.** Role użytkowników i zakres ich uprawnień w aplikacji HelpDesk IT (rozdział 1.2).
- **Tabela 2.** Zestawienie wykorzystanych technologii i narzędzi w aplikacji HelpDesk IT (rozdział 3.1).
- **Tabela 3.** Zestawienie klas modelu danych i reguł walidacji w aplikacji HelpDesk IT (rozdział 3.2).
- **Tabela 4.** Zestawienie kontrolerów ASP.NET Core MVC, widoków Razor i uprawnień w aplikacji HelpDesk IT (rozdział 3.2.2).
- *(Tabele wymagań i wyników testów: [Specyfikacja-HelpDesk.md](Specyfikacja-HelpDesk.md) oraz [Raport-Testow.md](Raport-Testow.md)).*

### Spis rysunków
- **Rysunek 1.** Diagram przypadków użycia UML (`docs/diagramy/diagram-przypadkow-uzycia.svg`).
- **Rysunek 2.** Diagram związków encji ERD (`docs/diagramy/diagram-erd.svg`).
- **Rysunek 3.** Diagram sekwencji UML procesu obsługi zgłoszenia (`docs/diagramy/diagram-sekwencji-procesu.svg`).
- **Rysunek 4.** Makiety kluczowych ekranów `E-02`–`E-05` i mobile (`docs/makiety/makiety-helpdesk.html`).
- **Rysunek 5.** Ekran logowania `E-01` z komunikatem walidacji (`docs/zrzuty/rys05-logowanie.png`).
- **Rysunek 6.** Pulpit `E-02` i Lista zgłoszeń `E-03` (desktop + mobile) (`docs/zrzuty/rys06-pulpit.png`, `rys06b-pulpit-mobile.png`).
- **Rysunek 7.** Formularz nowego zgłoszenia `E-04` (`docs/zrzuty/rys07-nowe-zgloszenie.png`).
- **Rysunek 8.** Szczegóły zgłoszenia `E-05` z komentarzami i rozwiązaniem (`docs/zrzuty/rys08-szczegoly-zgloszenia.png`).
- **Rysunek 9.** Panel administracyjny: konta `E-06` i kategorie `E-07` (`docs/zrzuty/rys09-admin-konta.png`, `rys09b-admin-kategorie.png`).
- **Rysunek 10.** Moje konto `E-08` oraz informacje/dostępność `E-09` w wysokim kontraście (`docs/zrzuty/rys10-moje-konto.png`, `rys10b-informacje-kontrast.png`).
- **Rysunek 11.** Potok GitHub Actions CI oraz kontenery Docker Compose (`docs/zrzuty/rys11-github-actions-run.png`, `rys11b-docker-compose.png`).
- **Rysunek 12.** Mapa ekranów i przepływów nawigacyjnych aplikacji HelpDesk IT (rozdział 4).

### Spis listingów kodu
- **Listing 1.** Encja `Ticket` z walidacją i tokenem `RowVersion` (`Ticket.cs`).
- **Listing 2.** Wygaszanie nieaktywnej sesji cookie i globalny filtr anty-CSRF (`Program.cs`).
- **Listing 3.** Izolacja uprawnień na liście zgłoszeń (`TicketsController.cs`).
- **Listing 4.** Atomowe przejęcie zgłoszenia z obsługą konfliktu `RowVersion` (`TicketWorkflowService.cs`).
- **Listing 5.** Reguły ochrony ostatniego administratora i opiekuna otwartych spraw (`UserManagementService.cs`).
- **Listing 6.** Wieloetapowy `Dockerfile` z `--locked-mode` i użytkownikiem non-root `app` (`Dockerfile`).
