# Raport z testów i weryfikacji — HelpDesk IT

**Data wykonania:** 29.11.2026  
**Wersja / Commit bazowy:** `v1.0.0` (testy automatyczne i kontenerowe wykonane na `7b28b09` + pełny przebieg przed wydaniem `v1.0.0`)  
**Środowisko lokalne:** Windows 11 IoT Enterprise LTSC (10.0.26100), Intel Core i5-1135G7 @ 2.40 GHz (4C/8T), 15,7 GB RAM, .NET SDK `10.0.404`, Docker Desktop (WSL2), SQL Server `2022-CU16-ubuntu-22.04`  
**Środowisko CI:** GitHub Actions `ubuntu-latest`, .NET SDK `10.0.404` (`global.json`), `dotnet restore --locked-mode`, Docker Build

---

## 1. Zestawienie testów T-01 – T-19

| ID | Data | Commit / wersja | Środowisko | Dane wejściowe | Oczekiwany wynik | Rzeczywisty wynik | Status | Dowód | Uwagi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **T-01** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Aktywne konto + poprawne hasło; błędne hasło; nieistniejący e-mail; wylogowanie + żądanie `/Dashboard` | Poprawne logowanie przekierowuje do pulpitu; błędne dane zwracają ogólny komunikat; wylogowanie blokuje zasoby chronione | Wszystkie 4 przypadki potwierdzone (ogólny komunikat „Nieprawidłowy adres e-mail lub hasło.”, po wylogowaniu `302 → /Account/Login`) | **ZALICZONY** | `AuthAndHealthTests`: `ProtectedDashboard_RedirectsToLogin_WhenAnonymous`, `Login_Succeeds_ForActiveUser_AndLogoutRevokesAccess`, `Login_ReturnsGenericError_ForInvalidCredentials` | Zgodne z `WF-01`, `PU-01` |
| **T-02** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Lista `/Users`; utworzenie konta; duplikat e-maila; dezaktywacja aktywnej sesji; dezaktywacja ostatniego admina; odebranie roli opiekunowi otwartej sprawy | Lista bez haseł/skrótów; duplikat odrzucony; sesja dezaktywowana natychmiast; ostatni admin i opiekun chronieni | Wszystkie reguły zadziałały; brak `AQAAAA`/`PasswordHash` na liście; ostatni admin i opiekun zablokowani bez zmian w bazie | **ZALICZONY** | `UsersAndPasswordTests.T02_...` oraz `AuthAndHealthTests.DeactivatedUser_LosesAccessInExistingSession` | Zgodne z `WF-02`, `PU-07` |
| **T-03** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Zmiana hasła na `/Account/Manage` z błędnym obecnym hasłem, a następnie z poprawnym obecnym i silnym nowym | Błędne obecne hasło nie zmienia hasła; po poprawnej zmianie stare hasło nie loguje, nowe loguje | Zgodny z oczekiwanym (stare hasło odrzucone po zmianie, nowe loguje poprawnie) | **ZALICZONY** | `UsersAndPasswordTests.T03_User_CanChangeOwnPassword_AndInvalidAttemptsKeepOldPassword` | Zgodne z `WF-03` |
| **T-04** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | POST `/Tickets/Create` z poprawnymi danymi, podrobionymi `CreatedById`/`Status`/`AssignedToId`, `<script>` oraz nieaktywną kategorią (bez JS) | Serwer nadaje autora z sesji, status `New`, odrzuca nieaktywną kategorię, eskapuje HTML, przekierowuje PRG | Zgodny z oczekiwanym (`CreatedById` z sesji, `Status=New`, `&lt;script&gt;`, nieaktywna kategoria odrzucona) | **ZALICZONY** | `TicketsAndCategoriesTests.Requester_CanCreateTicket_IgnoringSpoofedFields_AndEscapingHtml` i test nieaktywnej kategorii | Zgodne z `WF-04`, `WF-11`, `PU-02` |
| **T-05** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Konto `anna.nowak@example.local`: `/Tickets`, `/Tickets?q=VPN` (tytuł Marka), `/Tickets/Details/{idMarka}` | Lista i wyszukiwarka pokazują wyłącznie sprawy Anny; cudze ID zwraca `404 NotFound` | Lista i wyszukiwarka izolowane; bezpośrednie żądanie cudzego ID zwróciło `HTTP 404` | **ZALICZONY** | `TicketsAndCategoriesTests.Requester_IsIsolatedFromOtherUsersTickets_ListFiltersAndDetailsReturn404` | Zgodne z `WF-05`–`WF-07`, `WN-02` |
| **T-06** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Konto `helpdesk@example.local`: `/Tickets`, filtr `?status=3`, wyszukiwanie frazą bez wyników | Pracownik widzi wszystkie sprawy; filtry zawężają wyniki; brak wyników daje czytelny komunikat | Lista pokazała wszystkie sprawy, filtr `Resolved` zostawił wyłącznie `DBeaver`, pusty wynik wyświetlił komunikat | **ZALICZONY** | `TicketsAndCategoriesTests.Agent_SeesAllTickets_AndCanSearchByNumberAndStatus` | Zgodne z `WF-06`, `PU-03` |
| **T-07** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Komentarz autora z `<img onerror=...>`, pusty, >2000 zn., obcy zgłaszający, pracownik, sprawa zamknięta | HTML eskapowany; pusty/za długi odrzucony; obcy dostaje `404`; po rozwiązaniu brak możliwości komentowania | Wszystkie 6 wariantów przeszło bez zapisu nieuprawnionych komentarzy | **ZALICZONY** | `TicketWorkflowTests.T07_Comments_...` oraz końcówka `T09_Resolve_...` | Zgodne z `WF-08`, `PU-05`, `WN-03` |
| **T-08** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Dwóch pracowników (`helpdesk` i `agent2`) pobiera tę samą wersję `RowVersion` i wysyła POST `/Tickets/Claim/{id}` | Pierwszy pracownik przejmuje sprawę (`InProgress`); drugi ze starą wersją nie nadpisuje opiekuna | Pierwszy przejął sprawę, drugi otrzymał konflikt bez nadpisania `AssignedToId` | **ZALICZONY** | `TicketWorkflowTests.T08_ClaimTicket_ConcurrentSecondClaimFailsWithoutOverwritingFirstAgent` | Zgodne z `WF-09`, `WN-05`, `PU-04` |
| **T-09** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Próba `Nowe → Rozwiązane`; próba obcego pracownika; opis `<10` zn.; poprawne rozwiązanie przez opiekuna | Tylko przypisany opiekun w stanie `W realizacji` z opisem ≥10 zn. zamyka sprawę | Zablokowano skok z `Nowe`, obcego pracownika i krótki opis; poprawne żądanie zapisało `Resolved` i `ResolvedAt` | **ZALICZONY** | `TicketWorkflowTests.T09_Resolve_BlocksDirectNewToResolved_OtherAgent_ShortText_AndClosesComments` | Zgodne z `WF-10`, `WF-11`, `PU-06` |
| **T-10** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | Admin dodaje kategorię, próbuje duplikatu po normalizacji, dezaktywuje ją; zgłaszający próbuje jej użyć | Duplikat odrzucony; nieaktywna kategoria znika z formularza i jest odrzucana w POST, zachowując stare relacje | Zgodny z oczekiwanym; dodatkowo potwierdzono brak dostępu czystego Admina do `/Tickets` | **ZALICZONY** | `TicketsAndCategoriesTests.PureAdmin_CannotReadTickets_AndCanManageCategoriesWithDeactivationRule` | Zgodne z `WF-12`, `PU-08` |
| **T-11** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + przeglądarka (`localhost:8080`) | Logowanie na `/Dashboard` jako Zgłaszający oraz Pracownik helpdesku | Liczniki odpowiadają zakresowi roli i prowadzą do `/Tickets?status=...` | Pulpit liczy statusy z zachowaniem izolacji roli i przekierowuje na przefiltrowaną listę | **ZALICZONY** | `DashboardController.cs`, `Views/Dashboard/Index.cshtml`, `AuthAndHealthTests` | Zgodne z `WF-13` |
| **T-12** | 29.11.2026 | `7b28b09` / `1.0.0` | Przeglądarka desktop + mobile (`320–360 px`) | Przejście formularza klawiaturą (`Tab`), przełączniki `Kontrast`/`A+`/`Domyślne`, powiększenie 200%, czytnik ekranu | Pełna obsługa klawiaturą, brak utraty funkcji, zapamiętane ustawienia, deklaracja w stopce | Mechanizmy zaimplementowane w `_Layout.cshtml`, `site.css`, `accessibility.js` i `Info.cshtml`; widok mobilny `360 px` i tryb wysokiego kontrastu zweryfikowane wizualnie (`rys06b-pulpit-mobile.png`, `rys10b-informacje-kontrast.png`). **Pełne przejście klawiaturą, powiększenie 200% oraz odczyt w Windows Narrator nadal wymagają ręcznego potwierdzenia przed oddaniem** | **DO POTWIERDZENIA RĘCZNEGO** | Kod `site.css`, `accessibility.js`, zrzuty `rys06b`/`rys10b` + lista kontrolna w sekcji 2 | Zgodne z `WF-14`, `WN-07`, `DA-01`–`DA-10` |
| **T-13** | 29.11.2026 | `7b28b09` / `1.0.0` | Docker SQL Server `2022-CU16` (`helpdesk-db-1`) + xUnit | Migracja `InitialSchema`; powtórny `DbInitializer`; `BACKUP DATABASE` → `RESTORE DATABASE HelpDeskItDb_RestoreTest` | Brak duplikatów przy ponownym starcie; pełna zgodność wierszy po odtworzeniu z kopii | `BACKUP`: 570 stron / `0,062 s`; `RESTORE`: 570 stron / `0,030 s`; zgodność 1:1 (`Users=4, Categories=6, Tickets=3, Comments=2`); idempotentność seeda potwierdzona w xUnit | **ZALICZONY** | `AuthAndHealthTests.DbInitializer_IsIdempotent` + wynik `sqlcmd` w sekcji 3 | Zgodne z `WF-15`, `WN-05`, `WN-09` |
| **T-14** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + `WebApplicationFactory` (.NET 10) | POST `/Tickets/Create` bez tokena anty-CSRF; POST `Claim`/`Resolve` przez Zgłaszającego; zewnętrzny `ReturnUrl` | Brak tokena → `400`; nieuprawniony POST → `AccessDenied`; zewnętrzny `ReturnUrl` ignorowany; brak sekretów w repo | `HTTP 400 BadRequest` bez tokena, `AccessDenied` dla zgłaszającego, zewnętrzny `ReturnUrl` zignorowany | **ZALICZONY** | `UsersAndPasswordTests.T14_...`, `TicketWorkflowTests.WF11_...`, `AuthAndHealthTests.Login_IgnoresExternalReturnUrl` | Zgodne z `WN-02`–`WN-04`, `WN-06` |
| **T-15** | 29.11.2026 | `7b28b09` / `1.0.0` | Docker Compose (Windows 11 LTSC, i5-1135G7 4C/8T, 15,7 GB RAM, SQL Server 2022) | `1003` zgłoszenia w bazie; 3 żądania rozgrzewkowe + 20 sekwencyjnych na `/Tickets` i 20 na `/Tickets/Details/1003` | Mediana czasu odpowiedzi ≤ `1000 ms` dla listy i szczegółów | Lista: mediana **`47,54 ms`** (min `40,90 ms`, avg `64,85 ms`, max `184,12 ms`). Szczegóły: mediana **`22,88 ms`** (min `19,84 ms`, avg `22,84 ms`, max `26,19 ms`) | **ZALICZONY** | Skrypt pomiarowy + log z SQL Server (szczegóły w sekcji 3) | Zgodne z `WN-08` (SHOULD); pomiar lokalny, nie produkcyjny |
| **T-16** | 29.11.2026 | `7b28b09` / `1.0.0` | GitHub Actions `ubuntu-latest` + czysty build `Dockerfile` | Świeży klon repozytorium → `dotnet restore --locked-mode` → `dotnet build` → `dotnet test` → `docker build` | Odtwarzalna budowa i uruchomienie z czystej kopii bez ręcznych obejść | Pełny przebieg w CI (`0` błędów, `0` ostrzeżeń, 19/19 testów) oraz uruchomienie `docker compose up --build` | **ZALICZONY** | Workflow `.github/workflows/ci.yml` + `README.md` | Zgodne z `WN-01`, `WN-09`, `WN-10` |
| **T-17** | 29.11.2026 | `7b28b09` / `1.0.0` | Docker Compose (Windows 11 + WSL2) | `docker compose up --build`, `docker compose exec web id`, `GET http://localhost:8080/health` | Brak sekretów w repo; kontenery działają; proces non-root; `/health` zwraca stan bazy, wersję i commit; dane w wolumenie `helpdesk_sqldata` | `db` healthy, `web` na `:8080`, `uid=1654(app)` (non-root), `/health`: `{"status":"Healthy","database":"Connected","version":"0.5.0","commit":"7b28b09",...}` | **ZALICZONY** | Wynik `docker compose ps`, `id`, `/health` (sekcja 3) | Zgodne z `WN-11`; `.env` poza Git |
| **T-18** | 29.11.2026 | `7b28b09` / `1.0.0` | xUnit + logi kontenera `helpdesk-web-1` | Operacje: logowanie udane/nieudane, blokada, wylogowanie, przejęcie, rozwiązanie, utworzenie/edycja/blokada konta, zmiana hasła | Zdarzenia widoczne jako logi strukturalne z `SecurityEvent`, `UserId`, `Outcome`, bez haseł i treści zgłoszeń | Potwierdzone w logach: `SecurityEvent=LoginSucceeded`, `TicketClaim`, `TicketResolve`, `UserUpdateBlocked` itd., brak haseł i treści | **ZALICZONY** | Logi z uruchomienia testów i `AccountController`/`TicketWorkflowService`/`UserManagementService` | Zgodne z `WN-12` (SHOULD) |
| **T-19** | 29.11.2026 | `da73b25` → `7b28b09` | GitHub Actions (`ubuntu-latest`) | Push na `main` oraz Pull Requesty #1, #2, #3 | CI uruchamia `dotnet restore --locked-mode`, build, testy i `docker build` przy każdym pushu i PR | Wszystkie kroki zakończone statusem `success` (m.in. Run `46287242270` w 43 s) | **ZALICZONY** | Historia GitHub Actions repozytorium `Ellianel/HelpDesk-IT` | Zgodne z `WN-13` |

---

## 2. Lista kontrolna do ręcznego zamknięcia T-12 (dostępność WCAG 2.2 AA)

Przed oddaniem projektu wykonaj krótką sesję ręczną w przeglądarce na `http://localhost:8080` i zanotuj wynik:
1. **Klawiatura (`DA-01`):** przejdź `Tab` od paska adresu przez link „Przejdź do treści głównej”, logowanie, formularz „Nowe zgłoszenie”, listę i szczegóły — sprawdź widoczność pomarańczowej/niebieskiej ramki fokusu i brak pułapki klawiatury.
2. **Kontrast i wielkość tekstu (`DA-04`, `DA-08`):** kliknij `Kontrast`, potem `A+`, przejdź między Pulpitem, Listą i Szczegółami (ustawienia muszą się zachować), następnie kliknij `Domyślne`.
3. **Skalowanie 200% i ekran `360 px` (`DA-05`, `WN-07`):** w DevTools (`F12` → tryb urządzenia `360×800`) sprawdź, czy `/Tickets` przechodzi w układ kart bez poziomego paska przewijania oraz czy powiększenie `Ctrl +` do `200%` nie ucina przycisków.
4. **Czytnik ekranu (`DA-02`, `DA-07`):** uruchom wbudowanego w Windows **Narratora** (`Win + Ctrl + Enter`) na ekranie `/Tickets/Create` z pustym formularzem i sprawdź odczyt etykiet oraz komunikatów błędów.

---

## 3. Surowe dowody techniczne z Etapu 6

### 3.1. Kopia zapasowa i odtworzenie SQL Server (`T-13` / `WN-09`)
```text
BACKUP DATABASE successfully processed 570 pages in 0.062 seconds (71.761 MB/sec).
RESTORE DATABASE successfully processed 570 pages in 0.030 seconds (148.307 MB/sec).
Src      Users       Categories  Tickets     Comments
-------- ----------- ----------- ----------- -----------
Original           4           6           3           2
Restored           4           6           3           2
```

### 3.2. Pomiar wydajności przy 1003 zgłoszeniach (`T-15` / `WN-08`)
- **Sprzęt:** `11th Gen Intel(R) Core(TM) i5-1135G7 @ 2.40GHz (4C/8T)`, `15,7 GB RAM`, `Windows 11 IoT Enterprise LTSC (10.0.26100)`.
- **Warunki:** lokalny Docker Desktop (WSL2), kontener `helpdesk-web` (.NET 10, `Production`) + kontener `helpdesk-db` (SQL Server 2022 Linux), brak równoległego obciążenia, 3 żądania rozgrzewkowe, po 20 żądań sekwencyjnych z aktywną sesją `helpdesk@example.local`.
- **Wyniki:**
  - `/Tickets` (lista z paginacją 20/str.): min **`40,90 ms`**, mediana **`47,54 ms`**, średnia **`64,85 ms`**, max **`184,12 ms`**.
  - `/Tickets/Details/1003` (szczegóły zgłoszenia): min **`19,84 ms`**, mediana **`22,88 ms`**, średnia **`22,84 ms`**, max **`26,19 ms`**.
- **Ograniczenie:** pomiar lokalny na fikcyjnym zestawie danych służy wyłącznie weryfikacji progu demonstracyjnego (`≤ 1000 ms`) i nie określa wydajności produkcyjnej.

### 3.3. Weryfikacja kontenera i `/health` (`T-17` / `WN-11`)
```text
NAME             IMAGE                                                   STATUS                  PORTS
helpdesk-db-1    mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04   Up 47 minutes (healthy) 1433/tcp
helpdesk-web-1   helpdesk-web                                            Up 47 minutes           0.0.0.0:8080->8080/tcp

$ docker compose exec -T web id
uid=1654(app) gid=1654(app) groups=1654(app)

$ GET http://localhost:8080/health
{"status":"Healthy","database":"Connected","version":"0.5.0","commit":"7b28b09","utcTime":"2026-11-29T19:51:07.7869326+00:00"}
```
