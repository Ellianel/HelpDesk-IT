# Projekt i implementacja aplikacji internetowej do obsługi zgłoszeń informatycznych w małej organizacji

**Aplikacja:** HelpDesk IT  
**Przedmiot:** Programowanie aplikacji internetowych  
**Uczelnia:** Szkoła Wyższa im. Pawła Włodkowica w Płocku, kierunek Informatyka  
**Autorzy i numery albumów:** Michał Niekłań (nr albumu: 52512), Marcin Szychta (nr albumu: 54421)  
**Wersja:** 1.0 — implementacja v1.0.0, testy i dokumentacja końcowa, 29.11.2026  
**Status:** aplikacja zaimplementowana (100% MUST + rozszerzenia SHOULD), 19/19 testów automatycznych zaliczonych. Wyniki testów w [Raport-Testow.md](Raport-Testow.md), dokumentacja realizacji w [Dokumentacja-Koncowa.md](Dokumentacja-Koncowa.md). Dane autorów, podział prac (`DO-04`) oraz zrzuty ekranu `Rys. 5–11` są uzupełnione; przed oddaniem pozostaje ręczny audyt dostępności `T-12` (klawiatura, powiększenie 200%, Narrator).

## 1. Geneza i cel pracy

### 1.1. Problem i geneza

W małej organizacji problemy informatyczne mogą być zgłaszane telefonicznie, pocztą elektroniczną i przez komunikatory. Informacje o problemie, osobie odpowiedzialnej oraz wykonanych działaniach są wtedy rozproszone. Zgłaszający nie ma jednego miejsca do sprawdzenia postępów, a zespół wsparcia ma trudność z przeglądaniem otwartych spraw i ustalaniem odpowiedzialności.

Temat nawiązuje do doświadczenia autora w supporcie L1/L2 oraz zainteresowania organizacją obsługi zgłoszeń. Problem opisuje modelową organizację. Nie przeprowadzono jeszcze badania użytkowników ani pomiaru skali problemu w konkretnej firmie.

### 1.2. Cel i wizja systemu

Celem jest zaprojektowanie i implementacja aplikacji internetowej, która gromadzi zgłoszenia informatyczne, pozwala przypisać pracownika odpowiedzialnego i przechowuje komunikację dotyczącą rozwiązania problemu.

HelpDesk IT jest wewnętrznym systemem obsługi zgłoszeń dla małej organizacji. Jest przeznaczony dla jej pracowników, zespołu wsparcia oraz administratora kont. Podstawowe usługi to rejestrowanie problemów, śledzenie statusu, komentowanie i dokumentowanie rozwiązania.

Użytkownik wprowadza zgłoszenie przez formularz. Wersja podstawowa nie pobiera automatycznie wiadomości z poczty ani komunikatorów.

### 1.3. Kryteria sukcesu

Są to proponowane kryteria odbioru, a nie wyniki już przeprowadzonych badań.

| ID | Kryterium | Sposób sprawdzenia |
| --- | --- | --- |
| KS-01 | Działa proces utworzenie → przejęcie → komentarz → rozwiązanie | Scenariusze PU-02, PU-04, PU-05 i PU-06 na fikcyjnych danych |
| KS-02 | Zgłaszający ma dostęp wyłącznie do własnych spraw | Testy listy, liczników i bezpośrednich żądań z cudzym ID |
| KS-03 | Dane pozostają po restarcie | Ponowne uruchomienie i odczyt zgłoszenia wraz z komentarzami |
| KS-04 | Każde wymaganie podstawowe ma dowód weryfikacji | Tabela testów z datą, wersją kodu i wynikiem |
| KS-05 | Kluczowy proces da się wykonać klawiaturą | Ręczny test logowania, formularza, listy i szczegółów |
| KS-06 | Projekt jest odtwarzalny | Budowa i testy w GitHub Actions kończą się sukcesem; uruchomienie z nowej kopii repozytorium według README |

### 1.4. Zespół i podział prac

Projekt jest realizowany w grupie dwuosobowej, zgłoszonej w kursie. Temat jest własny. Michał Niekłań odpowiada za analizę, projekt, implementację, konteneryzację, potok CI, testy automatyczne oraz weryfikację wydajności i kopii zapasowej; Marcin Szychta odpowiada za przegląd dokumentacji i makiet, uruchomienie i testy funkcjonalne aplikacji, wykonanie zrzutów ekranu (`Rys. 5–10`) oraz aktualizację dokumentacji końcowej. Szczegółowy podział prac i informacja o wykorzystaniu AI znajdują się w [Dokumentacja-Koncowa.md](Dokumentacja-Koncowa.md).

## 2. Analiza zadania

### 2.1. Wymagania ogólne i kontekst użycia

Aplikacja obsługuje jedną organizację, ma polskojęzyczny interfejs i działa w przeglądarce na komputerze oraz telefonie. Dane przechowuje w SQL Server. Użytkownik niezalogowany może otworzyć logowanie i informacje o aplikacji. Pozostałe obszary wymagają uwierzytelnienia.

Wersja zaliczeniowa jest demonstracją lokalną z fikcyjnymi danymi; publiczne wdrożenie nie jest planowane. Kod jest przechowywany w repozytorium GitHub, którego adres przesyła się w kursie. Aplikacja jest przygotowana do uruchomienia także w kontenerze Linux (sekcja 6.4), co pozwoli wykorzystać ją jako aplikację badaną w planowanej pracy inżynierskiej.

### 2.2. Grupa docelowa

| Grupa | Potrzeba | Wpływ na projekt |
| --- | --- | --- |
| Pracownik organizacji | Szybkie zgłoszenie problemu i sprawdzenie postępów; podstawowa znajomość przeglądarki | Prosty formularz, własna lista, zrozumiałe statusy |
| Pracownik helpdesku | Praca z wieloma sprawami i jasny podział odpowiedzialności | Wyszukiwanie, filtry, przypisanie pracownika |
| Administrator | Utrzymanie kont, ról i kategorii | Oddzielny panel, walidacja zmian i ochrona ostatniego administratora |

Uwzględniamy użytkowników korzystających z klawiatury, powiększenia tekstu i technologii asystujących. Opis grup jest założeniem projektowym; nie przedstawia wyników przeprowadzonych wywiadów.

### 2.3. Rozwiązania konkurencyjne

Wstępne porównanie opiera się na oficjalnych opisach funkcji [S-06, S-07], sprawdzonych 08.11.2026. Nie wykonano testów porównawczych ani analizy kosztów wdrożenia.

| Kryterium | GLPI | Zammad | Planowany HelpDesk IT |
| --- | --- | --- | --- |
| Zakres | Zgłoszenia i zarządzanie zasobami IT | Obsługa zgłoszeń i komunikacji z użytkownikami | Podstawowy proces obsługi zgłoszenia jednej organizacji |
| Dodatkowe możliwości | Inwentaryzacja sprzętu i oprogramowania | Baza wiedzy, historia zmian, integracje przez API | Kategorie, role i proste statystyki |
| Wniosek dla projektu | Przykład powiązania wsparcia z zarządzaniem IT | Przykład organizacji komunikacji i pracy nad sprawą | Zakres możliwy do samodzielnego zaprojektowania i przetestowania |

Istnieją dojrzałe rozwiązania tego problemu. Uzasadnieniem własnej aplikacji jest cel dydaktyczny i wykonanie ograniczonego, jawnie zdefiniowanego procesu. Nie zakładamy przewagi ekonomicznej ani funkcjonalnej nad gotowymi produktami. Pełniejszy przegląd wymagałby porównania konkretnych wersji, licencji, kosztów i sposobów wdrożenia.

### 2.4. Użytkownicy i role

Konta tworzy administrator. Publiczna rejestracja nie należy do pierwszej wersji. ASP.NET Core Identity obsługuje konta, hasła i sesje; aplikacja dodatkowo sprawdza dostęp do konkretnych zgłoszeń.

| Operacja | Zgłaszający | Pracownik helpdesku | Administrator |
| --- | --- | --- | --- |
| Logowanie, wylogowanie, zmiana własnego hasła | Tak | Tak | Tak |
| Utworzenie zgłoszenia | Tak | Z dodatkową rolą Zgłaszający | Z dodatkową rolą Zgłaszający |
| Odczyt zgłoszeń i komentarzy | Własne | Wszystkie | Według dodatkowo nadanych ról |
| Dodanie komentarza do otwartej sprawy | Własne | Wszystkie | Według dodatkowo nadanych ról |
| Przejęcie wolnego zgłoszenia | Nie | Tak, przypisanie do siebie | Z rolą Pracownik helpdesku |
| Rozwiązanie zgłoszenia | Nie | Tylko przypisanego do siebie | Z rolą Pracownik helpdesku, według tych samych zasad |
| Statystyki zgłoszeń | Własne | Wszystkie | Według dodatkowo nadanych ról |
| Zarządzanie kontami, rolami i kategoriami | Nie | Nie | Tak |

Role mogą się łączyć. Rola pracownika helpdesku daje widoczność wszystkich spraw także wtedy, gdy konto ma rolę zgłaszającego. Sama rola administratora nie daje odczytu treści zgłoszeń, ale pozwala nadawać role i pozostaje rolą zaufaną. To proponowana decyzja projektowa, a nie wymóg narzucony przez prowadzącego.

### 2.5. Wymagania funkcjonalne

Wymagania WF-01–WF-15 tworzą proponowany zakres podstawowy. Szczegółowe testy zostaną rozwinięte podczas implementacji.

| ID | Funkcja | Kryterium odbioru |
| --- | --- | --- |
| WF-01 | Logowanie i wylogowanie | Aktywne konto z poprawnym hasłem uzyskuje dostęp. Błędne dane dają ogólny komunikat. Po wylogowaniu chronione zasoby wymagają ponownego logowania. |
| WF-02 | Konta i role | Administrator tworzy konto, nadaje role i dezaktywuje konto. Konto nieaktywne traci dostęp do chronionych funkcji także w istniejącej sesji. Nie można dezaktywować ani pozbawić roli ostatniego aktywnego administratora. |
| WF-03 | Zmiana własnego hasła | Wymaga poprawnego obecnego hasła i nowego zgodnego z polityką. Błędne dane nie zmieniają hasła. Lista użytkowników nie pokazuje haseł ani ich skrótów. |
| WF-04 | Dodanie zgłoszenia | Formularz zapisuje tytuł, opis, aktywną kategorię i priorytet. Serwer nadaje numer, autora, czas i status Nowe. Niepoprawne dane nie są zapisywane. |
| WF-05 | Lista zgłoszeń | Zgłaszający widzi własne sprawy; pracownik wszystkie. Widać numer, tytuł, kategorię, priorytet, status, datę i przypisanie. Domyślnie najnowsze są pierwsze. |
| WF-06 | Wyszukiwanie i filtry | Wyszukiwanie po tytule lub numerze, łączenie filtrów statusu, priorytetu i kategorii, do 20 wyników na stronie. Brak wyników daje czytelny komunikat. Filtry nie omijają uprawnień. |
| WF-07 | Szczegóły zgłoszenia | Uprawniony użytkownik widzi treść i komentarze w kolejności czasu. Zmiana ID w adresie przez obcego zgłaszającego nie ujawnia danych. |
| WF-08 | Komentarze | Autor zgłoszenia i pracownicy mogą komentować otwartą sprawę. Serwer ustala autora i czas. Komentarz jest widoczny dla wszystkich uprawnionych do zgłoszenia. |
| WF-09 | Przejęcie zgłoszenia | Pracownik przypisuje do siebie sprawę Nowe i nieprzydzieloną, zmieniając stan na W realizacji. Przy równoczesnej próbie dwóch osób tylko jedna operacja jest zapisywana. |
| WF-10 | Rozwiązanie zgłoszenia | Przypisany pracownik podaje opis rozwiązania. System zmienia W realizacji na Rozwiązane i zapisuje czas. Inny pracownik nie może wykonać tej operacji. |
| WF-11 | Ochrona procesu | Zmiana danych żądania nie pozwala podmienić autora, dowolnie przypisać pracownika ani ominąć przejść statusu. Odrzucone operacje nie zmieniają danych. |
| WF-12 | Kategorie | Administrator dodaje, zmienia nazwę i dezaktywuje kategorię. Nazwy są unikalne. Nieaktywna kategoria pozostaje w istniejących zgłoszeniach, ale nie można wybrać jej w nowym. |
| WF-13 | Pulpit | Liczniki Nowe, W realizacji i Rozwiązane odpowiadają zakresowi danych roli. Wybór licznika prowadzi do listy z filtrem. |
| WF-14 | Preferencje dostępności | Dostępne są wysoki kontrast, większy tekst i powrót do ustawień domyślnych. Ustawienia zachowują się między ekranami i działają z klawiaturą. |
| WF-15 | Dane startowe | Migracje tworzą bazę. Inicjalizacja dodaje role, kategorie i fikcyjne zgłoszenia bez duplikowania przy kolejnym uruchomieniu. Hasło pierwszego administratora pochodzi spoza repozytorium. |

### 2.6. Wymagania niefunkcjonalne

| ID | Wymaganie | Kryterium odbioru |
| --- | --- | --- |
| WN-01 | Technologia | MVC na .NET 10, EF Core z SQL Server, Identity, Razor i własny arkusz stylów CSS (bez frameworka Bootstrap, aby mieć pełną kontrolę nad kontrastem, fokusem i trybem wysokiego kontrastu). Budowa działa na wersji SDK przypiętej w global.json. Kod nie zależy od funkcji dostępnych tylko w Windows. |
| WN-02 | Uprawnienia serwerowe | Chronione żądania sprawdzają sesję, rolę i dostęp do obiektu. Ukrycie przycisku nie zastępuje autoryzacji. Testy obejmują odczyt i zmianę danych. |
| WN-03 | Bezpieczeństwo formularzy i zapytań | Walidacja działa bez JavaScript. Operacje zmieniające dane wymagają tokena anty-CSRF. Opisy i komentarze są zwykłym tekstem; widoki nie używają Html.Raw dla danych użytkownika. Wyszukiwanie i filtry korzystają wyłącznie z LINQ lub zapytań parametryzowanych, bez składania SQL z tekstu. Przekierowanie po logowaniu prowadzi tylko do adresów lokalnych. |
| WN-04 | Hasła i konfiguracja | Identity obsługuje hasła. Sekrety nie trafiają do kodu ani logów. Działa HTTPS. Polityka haseł i blokady logowania jest opisana i przetestowana. |
| WN-05 | Trwałość i spójność | Restart nie usuwa danych. Klucze obce chronią relacje. Konflikty aktualizacji nie powodują cichego nadpisania. |
| WN-06 | Błędy i diagnostyka | Czytelny komunikat dla użytkownika; szczegóły w logu bez haseł, tokenów i treści zgłoszeń. Tryb demonstracyjny nie pokazuje stosu wyjątków. |
| WN-07 | Interfejs | Kluczowe ekrany sprawdzone przy 360, 768 i 1440 px oraz powiększeniu 200%. Lista może przechodzić w układ kart. Obowiązuje lista kontroli z sekcji 2.7. |
| WN-08 | Wydajność demonstracyjna | Cel: mediana odpowiedzi listy i szczegółów do 1 s przy 1000 fikcyjnych zgłoszeń, po rozgrzaniu, po 20 żądań, lokalnie bez równoległego obciążenia. Raport podaje sprzęt, warunki i maksimum. |
| WN-09 | Odtwarzalność | README opisuje konfigurację, migracje, dane startowe, testy i uruchomienie. Wykonana próba kopii i odtworzenia bazy do oddzielnej bazy testowej. |
| WN-10 | Testy i dokumentacja | Testy obejmują walidację, uprawnienia i stany. Opis funkcji zawiera wyjaśnienie, kod i dowód działania powiązany z wersją aplikacji. |
| WN-11 | Konfiguracja i kontener | Connection string i sekrety pochodzą z konfiguracji: lokalnie user-secrets, w kontenerze zmienne środowiskowe; repozytorium nie zawiera sekretów, także w historii. Wieloetapowy Dockerfile używa obrazu bazowego przypiętego do konkretnej wersji, a aplikacja w kontenerze działa jako użytkownik inny niż root. docker-compose uruchamia aplikację z SQL Server, którego dane leżą w nazwanym wolumenie. Endpoint /health sprawdza połączenie z bazą i zwraca wersję aplikacji oraz identyfikator commita. |
| WN-12 | Zdarzenia bezpieczeństwa | Logowanie udane i nieudane, blokada konta, zmiany ról i aktywności kont, przejęcie i rozwiązanie zgłoszenia są zapisywane jako logi strukturalne z czasem, identyfikatorem użytkownika i wynikiem, bez haseł i treści zgłoszeń. |
| WN-13 | Powtarzalna budowa | Wersja SDK jest przypięta w global.json, wersje pakietów zarządzane centralnie (Directory.Packages.props) i zamrożone plikami packages.lock.json; CI przywraca pakiety w trybie zablokowanym. Workflow CI buduje projekt, uruchamia testy i buduje obraz przy każdym pushu i pull requeście. Wersje akcji GitHub Actions są przypięte. |

Progi WN-08 to propozycja projektowa do potwierdzenia po próbie technicznej. Nie są wymaganiami podanymi przez prowadzącego ani uzyskanymi wynikami. Pomiar lokalny nie określa wydajności wdrożenia produkcyjnego.

### 2.7. Dostępność i wymagania interfejsu

Zarządzenie uczelni zawiera wytyczne i listę kontroli, a układ pracy z 2025 r. wskazuje WCAG 2.2 AA [S-03, S-05]. Przyjmujemy WCAG 2.2 AA jako cel do uzgodnienia dla zaliczenia. Poniższe kontrole startowe nie są pełnym audytem ani deklaracją zgodności [S-08].

| ID | Kontrola startowa | Weryfikacja |
| --- | --- | --- |
| DA-01 | Pełna obsługa klawiaturą, widoczny fokus, brak pułapki | Ręczne przejście głównego procesu bez myszy |
| DA-02 | Etykiety pól i tekstowe błędy wskazujące pole | Niepoprawne formularze, odczyt etykiet i komunikatów |
| DA-03 | Statusy i instrukcje nie opierają się wyłącznie na kolorze | Przegląd listy, szczegółów i pulpitu |
| DA-04 | Kontrast tekstu zwykłego co najmniej 4,5:1, dużego 3:1 i istotnych elementów UI 3:1 | Pomiar kolorów, w tym stanów aktywnych i błędów |
| DA-05 | Powiększenie 200% i wąski ekran nie usuwają funkcji | Test także przy szerokości odpowiadającej 320 CSS px |
| DA-06 | Język polski w HTML, sensowne tytuły, nagłówki, możliwość pominięcia menu | Kontrola struktury i działania odnośnika |
| DA-07 | Nagłówki tabel, nazwy przycisków i odpowiednie teksty alternatywne grafik | Przegląd HTML i próba z czytnikiem ekranu |
| DA-08 | Przełączniki kontrastu i wielkości tekstu są dostępne i zapamiętywane lokalnie | Przejście przez kilka ekranów po zmianie ustawień |
| DA-09 | Tytuł każdej strony w formacie „Nazwa ekranu – HelpDesk IT”; odnośniki zrozumiałe poza kontekstem, bez „Więcej” i „Kliknij tu” | Przegląd znaczników title i treści odnośników |
| DA-10 | Odnośnik do deklaracji dostępności w stopce każdej strony | Kontrola stopki na wszystkich ekranach |

Przełączniki, format tytułów i odnośnik do deklaracji dostępności wynikają z uczelnianych wytycznych [S-03, s. 8–9]; same nie zapewniają dostępności. Deklaracja w aplikacji demonstracyjnej ma charakter wzorcowy: opisuje sprawdzone ekrany, metodę oceny, skróty klawiaturowe i znane ograniczenia, ale nie jest deklaracją zgodności z ustawą. Raport połączy testy automatyczne i ręczne oraz wskaże sprawdzone ekrany, kryteria i ograniczenia. Pełna ocena WCAG wymaga dodatkowo przejścia wszystkich właściwych kryteriów A i AA, w tym dotyczących uwierzytelniania i rozmiarów celów.

### 2.8. Dane, wymagania prawne i źródła

Do demonstracji używamy danych fikcyjnych. Konto zawiera nazwę wyświetlaną, e-mail jako login i dane techniczne Identity. Formularz zgłoszenia informuje, aby nie wpisywać haseł ani sekretów. Opisujemy zasady dostępu, działanie sesji i przechowywanie preferencji. Aplikacja używa wyłącznie niezbędnych plików cookie: sesji uwierzytelniania i tokena anty-CSRF. Preferencje dostępności są przechowywane w przeglądarce. Informację o tym zawiera ekran E-09. Nie planujemy reklam ani analityki marketingowej.

Dostarczony tekst ustawy z 2019 r. jest opracowaniem z 2023 r. [S-04]. Specyfikacja nie rozstrzyga aktualnych obowiązków prawnych konkretnego wdrożenia i nie stanowi deklaracji zgodności z ustawą ani RODO. Przed realnym wdrożeniem trzeba ustalić podmiot odpowiedzialny, kontekst użycia, okresy przechowywania i aktualne wymagania.

Dla bibliotek, ikon i materiałów zapisujemy źródła oraz licencje. Licencję projektu wybierzemy po ustaleniu zasad publikacji. Dokumentacja opisuje faktyczne wykorzystanie AI; autor weryfikuje treść i odpowiada za rozumienie oraz poprawność rozwiązania.

### 2.9. Granice zakresu

Poza wersją podstawową: załączniki, import poczty, powiadomienia e-mail, czat, SLA, inwentaryzacja sprzętu, wiele organizacji, API dla zewnętrznych systemów, AD/SSO i rozbudowane raporty. Nie planujemy edycji ani usuwania komentarzy, usuwania zgłoszeń, ponownego otwierania zakończonej sprawy ani przekazywania jej innemu pracownikowi. Te funkcje mogą być rozszerzeniami.

### 2.10. Priorytety zakresu

Aplikacja ma pozostać prosta. Zakres dzielimy na wymagania obowiązkowe dla zaliczenia (MUST) i wartościowe, ale możliwe do przesunięcia przy braku czasu (SHOULD).

| Priorytet | Wymagania |
| --- | --- |
| MUST | WF-01–WF-15; WN-01–WN-07; WN-09 w zakresie README, migracji i uruchomienia; WN-10; WN-11; WN-13; DA-01–DA-10 |
| SHOULD | WN-08 (pomiar wydajności); WN-09 w zakresie kopii i odtworzenia bazy; WN-12 |

WN-11 (kontener) nie jest wymagany przez prowadzącego, ale traktujemy go jako obowiązkowy, bo działający obraz jest pierwszym warunkiem pracy inżynierskiej (sekcja 6.4). Wymagania SHOULD realizujemy, jeśli pozwoli na to czas; ich brak nie blokuje zaliczenia.

## 3. Reguły biznesowe i scenariusze użytkowników

### 3.1. Stany i przypisanie zgłoszenia

| Stan | Warunek | Dostępne działania |
| --- | --- | --- |
| Nowe | Utworzone, bez opiekuna | Odczyt, komentarze, przejęcie |
| W realizacji | Przypisany aktywny pracownik helpdesku | Odczyt, komentarze; opiekun może rozwiązać sprawę |
| Rozwiązane | Zapisane rozwiązanie i czas | Odczyt zgłoszenia i historii komentarzy |

Dozwolona kolejność: **Nowe → W realizacji → Rozwiązane**. Przejęcie i zmiana stanu są jedną operacją. Nie ma bezpośredniego przejścia Nowe → Rozwiązane. Po utworzeniu tytuł i opis pozostają niezmienne; uzupełnienia trafiają do komentarzy.

Administrator nie może dezaktywować pracownika ani odebrać mu roli Pracownik helpdesku, jeśli ma on nierozwiązane przypisane sprawy. Aplikacja wyjaśnia odmowę. To świadome ograniczenie pierwszej wersji, wynikające z braku przekazywania zgłoszeń.

### 3.2. Historie użytkowników

- HU-01: Jako zgłaszający chcę opisać problem i otrzymać numer, aby móc wrócić do sprawy. Powiązanie: WF-04.
- HU-02: Jako zgłaszający chcę widzieć status i odpowiedzi dotyczące mojej sprawy. Powiązanie: WF-05, WF-07, WF-08.
- HU-03: Jako pracownik helpdesku chcę znaleźć i przejąć wolne zgłoszenie, aby odpowiedzialność była jasna. Powiązanie: WF-06, WF-09.
- HU-04: Jako pracownik helpdesku chcę zapisać rozwiązanie, aby udokumentować zakończenie obsługi. Powiązanie: WF-10.
- HU-05: Jako administrator chcę zarządzać kontami i kategoriami. Powiązanie: WF-02, WF-12.
- HU-06: Jako użytkownik klawiatury i większego tekstu chcę samodzielnie obsłużyć aplikację. Powiązanie: WF-14, WN-07.

### 3.3. PU-01 — Logowanie

**Aktor:** użytkownik z aktywnym kontem. **Warunek:** brak aktywnej sesji. **Wymaganie:** WF-01.

1. Użytkownik otwiera formularz i wpisuje e-mail oraz hasło.
2. System sprawdza dane przez Identity i aktywność konta.
3. System tworzy sesję i pokazuje ekran odpowiedni do ról.

**Alternatywy:** błędne dane, nieistniejące lub nieaktywne konto dają ogólny komunikat bez ujawniania istnienia adresu. **Wynik:** sesja albo brak dostępu.

### 3.4. PU-02 — Utworzenie zgłoszenia

**Aktor:** zgłaszający. **Warunki:** aktywna sesja i dostępna kategoria. **Wymagania:** WF-04, WF-11.

1. Użytkownik wybiera „Nowe zgłoszenie”.
2. Wypełnia tytuł, opis, kategorię i priorytet.
3. Serwer sprawdza dane i token anty-CSRF, ustala autora z sesji.
4. Zapisuje zgłoszenie Nowe i przekierowuje do szczegółów z numerem.

**Alternatywy:** błędne pola wyświetlają komunikaty z zachowaniem wartości. Kategoria dezaktywowana w międzyczasie wymaga ponownego wyboru. **Wynik:** jedno zgłoszenie; odświeżenie strony wynikowej nie powiela zapisu.

### 3.5. PU-03 — Wyszukanie i odczyt

**Aktor:** zgłaszający lub pracownik helpdesku. **Warunek:** aktywna sesja. **Wymagania:** WF-05–WF-07.

1. Użytkownik wpisuje frazę lub wybiera filtry na liście.
2. System ogranicza dane według uprawnień, filtruje i stronicuje.
3. Użytkownik wybiera sprawę, a system ponownie sprawdza dostęp i pokazuje szczegóły.

**Alternatywy:** brak wyników daje komunikat i możliwość wyczyszczenia filtrów. Cudze ID dla zgłaszającego zwraca 404 bez danych. **Wynik:** odczyt tylko uprawnionych danych.

### 3.6. PU-04 — Przejęcie zgłoszenia

**Aktor:** pracownik helpdesku. **Warunki:** stan Nowe, brak opiekuna. **Wymagania:** WF-09, WF-11.

1. Pracownik wybiera „Podejmij zgłoszenie”.
2. Serwer sprawdza rolę, aktywność, aktualny stan i wersję rekordu.
3. Atomowo przypisuje pracownika i zmienia stan na W realizacji.
4. Widok pokazuje przypisanie.

**Alternatywa:** równoczesne przejęcie przez inną osobę nie jest nadpisywane; system proponuje odświeżenie. **Wynik:** dokładnie jeden opiekun.

### 3.7. PU-05 — Komentarz

**Aktor:** autor sprawy lub pracownik helpdesku. **Warunek:** dostęp do otwartego zgłoszenia. **Wymaganie:** WF-08.

1. Użytkownik wpisuje i wysyła komentarz.
2. Serwer sprawdza uprawnienia, stan, treść i token anty-CSRF.
3. Zapisuje autora i czas, po czym przekierowuje do szczegółów.

**Alternatywy:** pusty lub zbyt długi komentarz nie jest zapisywany. Równoczesne rozwiązanie sprawy powoduje odmowę dodania komentarza po jej zamknięciu. **Wynik:** komentarz widoczny dla uprawnionych.

### 3.8. PU-06 — Rozwiązanie zgłoszenia

**Aktor:** przypisany pracownik. **Warunek:** W realizacji. **Wymagania:** WF-10, WF-11.

1. Pracownik wybiera rozwiązanie sprawy i wpisuje opis rozwiązania.
2. Serwer sprawdza przypisanie, stan, wersję rekordu i dane formularza.
3. Zapisuje opis, czas i status Rozwiązane.
4. Sprawa jest dostępna do odczytu; dodawanie komentarzy jest zamknięte.

**Alternatywy:** brak opisu, obcy pracownik lub konflikt wersji nie zmieniają stanu. **Wynik:** zakończona, udokumentowana sprawa.

### 3.9. PU-07 — Konta i role

**Aktor:** administrator. **Warunek:** aktywna sesja administratora. **Wymaganie:** WF-02.

1. Administrator wybiera utworzenie lub zmianę konta.
2. Podaje dane, role i aktywność.
3. System sprawdza unikalność e-maila i reguły ochrony kont.
4. Zapisuje zmianę przez Identity i odświeża listę.

**Alternatywy:** duplikat e-maila, utrata ostatniego administratora lub dezaktywacja opiekuna z otwartymi sprawami powodują odmowę. Hasło początkowe jest przekazywane poza repozytorium; późniejsza zmiana jest dostępna w profilu. **Wynik:** konto utworzone lub zmienione zgodnie z regułami.

### 3.10. PU-08 — Kategorie

**Aktor:** administrator. **Warunek:** aktywna sesja administratora. **Wymaganie:** WF-12.

1. Administrator dodaje nazwę lub zmienia istniejącą kategorię.
2. System sprawdza długość i unikalność.
3. Zapisuje zmianę; dezaktywowana pozycja znika z formularza nowych zgłoszeń.

**Alternatywy:** pusta lub zduplikowana nazwa daje błąd. **Wynik:** zaktualizowany słownik, zachowane relacje historyczne.

## 4. Architektura i model danych

### 4.1. Budowa aplikacji

Jedna aplikacja ASP.NET Core MVC: kontrolery obsługują żądania, ViewModele ograniczają pola formularzy, serwisy realizują reguły, EF Core zapisuje dane, a Razor prezentuje wyniki. Wydzielamy logikę przejęcia i rozwiązania, aby można ją było testować.

Przepływ: **przeglądarka → kontroler → kontrola uprawnień i serwis → EF Core → SQL Server → widok Razor**. Formularze nie mogą bezpośrednio ustawiać wszystkich pól encji. Autorzy, czasy i zmiany stanu są ustalane przez serwer.

### 4.2. ApplicationUser — użytkownik

Klasa rozszerza IdentityUser. Role i powiązania przechowują standardowe tabele Identity.

| Pole | Reguła | Cel |
| --- | --- | --- |
| Id | Klucz Identity | Identyfikator użytkownika |
| Email / UserName | Wymagany, unikalny e-mail jako login | Logowanie |
| DisplayName | 2–80 znaków | Nazwa wyświetlana |
| IsActive | bool | Dostęp do aplikacji |
| Pola Identity | Zarządzane przez framework | Skrót hasła, znaczniki bezpieczeństwa, blokady |

Nie przechowujemy własnego hasła jawnym tekstem. Dezaktywacja zamiast usuwania konta zachowuje autorstwo.

### 4.3. Ticket — zgłoszenie

| Pole | Typ lub ograniczenie |
| --- | --- |
| Id | int, klucz i numer zgłoszenia |
| Title | 5–150 znaków |
| Description | 10–5000 znaków |
| CategoryId | Wymagany klucz obcy |
| Priority | Enum Low / Medium / High; domyślnie Medium |
| Status | Enum New / InProgress / Resolved; domyślnie New |
| CreatedById | Wymagany klucz autora ustalany z sesji |
| AssignedToId | Opcjonalny klucz opiekuna |
| CreatedAt / UpdatedAt | DateTimeOffset w UTC, ustala serwer |
| ResolvedAt | Opcjonalny czas UTC, wymagany po rozwiązaniu |
| Resolution | Przy rozwiązaniu 10–5000 znaków |
| RowVersion | SQL Server rowversion do ochrony przed konfliktem zmian |

### 4.4. Comment — komentarz

| Pole | Typ lub ograniczenie |
| --- | --- |
| Id | int, klucz |
| TicketId | Wymagany klucz zgłoszenia |
| AuthorId | Wymagany klucz autora ustalany z sesji |
| Body | 1–2000 znaków po usunięciu skrajnych spacji |
| CreatedAt | DateTimeOffset w UTC |

### 4.5. Category — kategoria

| Pole | Typ lub ograniczenie |
| --- | --- |
| Id | int, klucz |
| Name | 2–60 znaków; unikalne po normalizacji |
| IsActive | bool; dostępność dla nowych spraw |

Limity są decyzjami projektowymi. Walidacja formularzy, serwisów i ograniczenia bazy muszą być spójne. Daty przechowujemy w UTC, a prezentujemy w opisanej strefie Europe/Warsaw.

### 4.6. Relacje i spójność

| Relacja | Liczność |
| --- | --- |
| Użytkownik → utworzone zgłoszenia | 1 do wielu; każda sprawa ma jednego autora |
| Użytkownik → przypisane zgłoszenia | 1 do wielu; sprawa ma zero lub jednego opiekuna |
| Kategoria → zgłoszenia | 1 do wielu; zgłoszenie wymaga kategorii |
| Zgłoszenie → komentarze | 1 do wielu; komentarz należy do jednej sprawy |
| Użytkownik → komentarze | 1 do wielu; komentarz ma jednego autora |
| Użytkownik ↔ rola | Wiele do wielu przez Identity |

Usuwanie użytkownika lub kategorii nie może kaskadowo usuwać historii. Unikalność kont i kategorii jest chroniona także w bazie. Przejęcie i rozwiązanie używają kontroli współbieżności. Zapis komentarza sprawdza status w tej samej spójnej operacji, aby nie dopisać go po równoczesnym zamknięciu sprawy.

## 5. Projekt interfejsu i prototypy

### 5.1. Mapa ekranów

| ID | Ekran | Zawartość i przejścia |
| --- | --- | --- |
| E-01 | Logowanie | E-mail, hasło, błędy; przejście do pulpitu lub panelu administratora |
| E-02 | Pulpit | Trzy liczniki i przejścia do filtrowanej listy |
| E-03 | Lista zgłoszeń | Wyszukiwanie, filtry, wyniki, stronicowanie; szczegóły i nowe zgłoszenie |
| E-04 | Nowe zgłoszenie | Formularz tytułu, opisu, kategorii i priorytetu |
| E-05 | Szczegóły | Dane, komentarze i rozwiązanie; akcje zależne od roli, opiekuna i stanu |
| E-06 | Konta | Lista, dodawanie, role i aktywność; tylko administrator |
| E-07 | Kategorie | Lista, dodawanie, nazwa i aktywność; tylko administrator |
| E-08 | Moje konto | Zmiana hasła i wylogowanie |
| E-09 | Informacje, dostępność i prywatność | Przeznaczenie demonstracyjne, deklaracja dostępności, skróty klawiaturowe, informacja o cookies i przetwarzanych danych, znane ograniczenia |

Wspólny układ zawiera nazwę, menu zależne od ról, nazwę użytkownika, profil, preferencje dostępności i stopkę z odnośnikami do deklaracji dostępności i informacji o prywatności. Administrator bez dodatkowych ról trafia po zalogowaniu do panelu administracyjnego.

### 5.2. Zakres makiet

Pierwsze makiety obejmują E-02, E-03, E-04 i E-05 na komputerze oraz reprezentatywny ekran mobilny (360 px). Pokazują także brak danych, błędy walidacji, fokus klawiatury, większy tekst i wysoki kontrast. Zostały przygotowane jako interaktywny prototyp offline w [makiety/makiety-helpdesk.html](makiety/makiety-helpdesk.html) oraz opisane wraz z mapą nawigacji i paletą WCAG w [Makiety.md](Makiety.md). Graficzne diagramy przypadków użycia, ERD i sekwencji znajdują się w [Diagramy.md](Diagramy.md) (pliki SVG w `diagramy/`).

## 6. Technologie i plan realizacji

### 6.1. Stos technologiczny

| Warstwa | Wybór |
| --- | --- |
| Aplikacja | C#, ASP.NET Core MVC, .NET 10 |
| Interfejs | Razor, własny arkusz stylów CSS (bez Bootstrapa), niewielkie skrypty JavaScript |
| Dane | EF Core 10; SQL Server LocalDB w codziennej pracy na Windows, SQL Server w kontenerze dla testów integracyjnych i docker-compose |
| Konta | ASP.NET Core Identity z rolami |
| Narzędzia | Visual Studio Community 2026, Git, GitHub, GitHub Actions |
| Kontenery | Docker Desktop z WSL2; obraz SQL Server dla Linux |
| Testy | Projekt testowy .NET; testy jednostkowe oraz integracyjne z SQL Server w kontenerze (Testcontainers) |

Użytkownik potwierdził Visual Studio 2026 z pakietem ASP.NET i SDK 10.0.403, uruchomienie LocalDB oraz zaufanie certyfikatowi HTTPS. Nie oznacza to utworzenia aplikacji HelpDesk. Wersje poprawek bibliotek zapisujemy przy inicjalizacji.

### 6.2. Organizacja repozytorium

Repozytorium jest prowadzone w serwisie GitHub; jego adres przesyła się w kursie. Katalogi: **src/HelpDesk.Web**, **tests/HelpDesk.Tests**, **docs** i **.github/workflows**. Pliki podstawowe: **README.md**, **LICENSE**, **.gitignore**, **.editorconfig**, **CHANGELOG.md**, **global.json**, **Directory.Packages.props**, **Dockerfile** i **docker-compose.yml**. Materiały źródłowe przedmiotu pozostają poza repozytorium.

Zasady pracy z Git:

- każda logiczna zmiana to osobny commit z opisem w czasie teraźniejszym, mówiącym co i dlaczego, np. „dodaje przejęcie zgłoszenia z kontrolą współbieżności”;
- gałąź **main** zawiera działającą wersję; nowe funkcje powstają na krótkich gałęziach **feat/…**, **fix/…**, **docs/…**;
- wersjonowanie MAJOR.MINOR.PATCH; wersja oddana do zaliczenia otrzymuje znacznik **v1.0.0**;
- od pierwszego commita żadne hasło ani connection string z hasłem nie trafia do repozytorium.

Workflow CI (GitHub Actions) buduje projekt i uruchamia testy od początku prac. Układ pracy z 2025 r. jest w kursie materiałem pomocniczym [S-05]. Korzystamy z niego jako listy dobrych praktyk; tablicę Kanban i ochronę gałęzi traktujemy jako opcjonalne.

### 6.3. Etapy

| Etap | Praca | Warunek zakończenia |
| --- | --- | --- |
| 1 | Opis projektu, diagramy i makiety | Przesłany opis projektu, diagramy przypadków użycia i ERD, makiety kluczowych ekranów |
| 2 | Repozytorium, CI, kontener, MVC, Identity, baza i migracje | Repozytorium na GitHubie; CI buduje, testuje i buduje obraz; docker-compose uruchamia aplikację z bazą; konto loguje się i wylogowuje |
| 3 | Kategorie, utworzenie i odczyt zgłoszenia | Autor widzi sprawę, obcy zgłaszający nie ma dostępu |
| 4 | Przejęcie, komentarze, rozwiązanie | Działa pełny proces i obsługa konfliktów |
| 5 | Konta, filtry, pulpit i dostępność | Wszystkie wymagania podstawowe mają implementację |
| 6 | Rozszerzenia SHOULD | Zdarzenia z WN-12 w logach; pomiar WN-08; próba kopii i odtworzenia bazy |
| 7 | Testy, dokumentacja i demonstracja | Wyniki, zrzuty, instrukcja uruchomienia i ograniczenia; znacznik v1.0.0 |

Daty wymagają poznania terminu zaliczenia i dostępnego czasu. Rozdział realizacji uzupełniamy na bieżąco: cel funkcji → opis → fragment kodu → rezultat i test, zgodnie z szablonem DOCX [S-01].

### 6.4. Przygotowanie pod pracę inżynierską

Planowana praca inżynierska autora ma roboczy tytuł „Projekt i implementacja potoku CI/CD z automatycznymi kontrolami bezpieczeństwa dla aplikacji konteneryzowanych oraz ocena skuteczności wykrywania podatności” [S-09]. Temat nie jest jeszcze zatwierdzony przez promotora. HelpDesk IT ma być w niej **obiektem badań, a nie głównym rezultatem**: potok buduje go, sprawdza i dopuszcza albo blokuje publikację obrazu. Badane są kontrole w pięciu kategoriach: sekrety, statyczna analiza kodu, zależności, obraz kontenera i konfiguracja Dockerfile.

Wynikają z tego zasady dla projektu zaliczeniowego:

- aplikacja zachowuje zakres przedmiotu; nie dodajemy funkcji wyłącznie na potrzeby potoku;
- gałąź main i wydania v1.x są wersją bazową: działają poprawnie i stosują dobre praktyki z WN-03, WN-11 i WN-13; nie oznacza to braku wszystkich podatności;
- workflow CI z budowaniem, testami i budową obrazu jest jednocześnie wariantem odniesienia do pomiaru narzutu czasowego kontroli;
- warianty z celowo wprowadzonymi problemami powstają dopiero w pracy inżynierskiej, w osobnych gałęziach lub repozytorium badawczym; nigdy nie trafiają do main ani do wydania;
- projekt przedmiotowy jest grupowy, a praca inżynierska indywidualna, dlatego udział autora, drugiej osoby i narzędzi AI w powstaniu kodu opisujemy jawnie w obu pracach, w tym w oświadczeniu o wykorzystaniu AI; historia commitów pokazuje, kto wprowadził zmianę, ale nie zastępuje tego opisu; autor musi rozumieć i umieć wyjaśnić każdy fragment kodu.

| Kategoria kontroli | Co zapewnia wersja bazowa | Naturalne miejsce przyszłego wariantu kontrolowanego |
| --- | --- | --- |
| Sekrety | Konfiguracja bez sekretów; user-secrets i zmienne środowiskowe | Atrapa hasła lub connection stringa w pliku appsettings |
| Analiza kodu | LINQ w wyszukiwaniu, brak Html.Raw dla danych użytkownika, tylko lokalne przekierowania, tokeny anty-CSRF | Wyszukiwanie składające SQL z tekstu; komentarz wyświetlany jako HTML; przekierowanie na dowolny adres; usunięta weryfikacja tokena |
| Zależności | Centralne wersje pakietów i pliki packages.lock.json | Pakiet NuGet w wersji ze znanym zgłoszeniem bezpieczeństwa, zmieniony w jednym miejscu |
| Obraz | Obraz bazowy przypięty do aktualnej wersji, wieloetapowa budowa | Starszy obraz bazowy z podatnymi składnikami |
| Konfiguracja Dockerfile | Użytkownik inny niż root, minimalny obraz uruchomieniowy | Uruchamianie jako root lub inne naruszenie wybranej reguły |

Tabela wskazuje kandydatów, a nie zamknięty katalog. Katalog przypadków, narzędzia (robocze: Gitleaks, analizator C# wybrany po próbie, Trivy) i polityka wydania są ustalane w pracy inżynierskiej. Nie dobieramy przypadków wyłącznie pod znane możliwości skanera. Endpoint /health z wersją i commitem służy do testu HTTP uruchomionego obrazu, a identyfikator commita pozwala powiązać uruchomioną wersję z obrazem sprawdzonym w potoku. Testy DAST, SBOM i podpisywanie obrazów nie należą do podstawowego zakresu pracy.

Wykorzystanie aplikacji z zaliczonego przedmiotu wymaga zgody promotora i prowadzącego (DO-06). Widoczność repozytorium wpływa na dostępność narzędzi: analiza kodu w GitHub może w repozytorium prywatnym wymagać płatnej licencji (DO-05).

## 7. Plan testów i odbioru

Wszystkie poniższe testy mają status początkowy **NIEWYKONANY**. Wyniki wpisujemy dopiero po uruchomieniu na określonej wersji aplikacji.

| Test | Zakres | Powiązanie |
| --- | --- | --- |
| T-01 | Poprawne i błędne logowanie, wylogowanie, dostęp po wylogowaniu | WF-01; PU-01 |
| T-02 | Konta, duplikat e-maila, role, nieaktywna sesja, ostatni administrator, opiekun otwartych spraw | WF-02; PU-07 |
| T-03 | Zmiana hasła i odrzucanie błędnych danych | WF-03 |
| T-04 | Zgłoszenie: poprawne i graniczne dane, błędna kategoria, fałszywy autor, wyłączony JavaScript | WF-04, WF-11; PU-02 |
| T-05 | Dwa konta zgłaszających: izolacja listy, filtrów, liczników i szczegółów | WF-05–WF-07, WF-13; WN-02 |
| T-06 | Szukanie po numerze i tytule, filtry, stronicowanie i brak wyników | WF-06; PU-03 |
| T-07 | Komentarz pusty, długi, obca lub zamknięta sprawa, HTML i równoczesne rozwiązanie | WF-08; PU-05; WN-03 |
| T-08 | Przejęcie, podmiana opiekuna i równoczesne żądania dwóch pracowników | WF-09, WF-11; PU-04; WN-05 |
| T-09 | Rozwiązanie: opiekun, obcy pracownik, brak opisu i niedozwolony stan | WF-10, WF-11; PU-06 |
| T-10 | Kategorie: dodanie, duplikat, zmiana, dezaktywacja, stare relacje | WF-12; PU-08 |
| T-11 | Liczniki pulpitu i przejścia do filtrowanej listy | WF-13 |
| T-12 | Klawiatura, kontrast, tekst, formularze, HTML, czytnik i ekran mobilny | WF-14; WN-07; DA-01–DA-08 |
| T-13 | Migracje, ponowna inicjalizacja, restart, kopia i odtworzenie bazy | WF-15; WN-05, WN-09 |
| T-14 | Brak anty-CSRF, nieuprawnione POST, błędy i brak sekretów w konfiguracji oraz logach | WN-02–WN-04, WN-06 |
| T-15 | Pomiar listy i szczegółów na opisanym zestawie danych | WN-08 |
| T-16 | Nowa kopia repozytorium: budowa, migracje, uruchomienie i testy według README | WN-01, WN-09, WN-10 |
| T-17 | Konfiguracja bez sekretów w repozytorium; docker-compose uruchamia aplikację z bazą; dane bazy przetrwają ponowne utworzenie kontenerów; proces w kontenerze nie działa jako root; /health zwraca stan bazy, wersję i commit | WN-11 |
| T-18 | Zdarzenia logowania, zmian ról i stanów zgłoszeń widoczne w logach bez danych wrażliwych | WN-12 |
| T-19 | CI buduje, testuje i buduje obraz przy każdym pushu; przywracanie pakietów w trybie zablokowanym odrzuca niezgodny plik blokad | WN-13 |

Format wyniku: **ID; data; commit/wersja; środowisko; dane wejściowe; oczekiwany wynik; rzeczywisty wynik; status; dowód; uwagi**. Testy integracyjne używają oddzielnej bazy. Zachowania specyficzne dla SQL Server, np. rowversion, sprawdzamy z tym silnikiem.

Demonstracja: administrator przygotowuje konta i kategorię; zgłaszający tworzy sprawę; pracownik ją przejmuje i komentuje; zgłaszający odpowiada; pracownik zapisuje rozwiązanie. Drugie konto demonstruje brak dostępu do cudzej sprawy. Pokaz obejmuje też formularz obsłużony klawiaturą i trwałość danych po restarcie.

## 8. Decyzje otwarte i ograniczenia

| ID | Kwestia | Stan i ustalenie |
| --- | --- | --- |
| DO-01 | Terminy przesłania opisu projektu, adresu repozytorium i oddania całości | Otwarte — sprawdzić terminy zadań w kursie |
| DO-02 | Obowiązywanie układu pracy z 2025 r. | Ustalone — materiał pomocniczy; podstawą jest szablon DOCX |
| DO-03 | Publiczne wdrożenie | Ustalone — lokalna demonstracja, możliwe uruchomienie w kontenerze |
| DO-04 | Autorzy | Zamknięte — Michał Niekłań (52512) i Marcin Szychta (54421); podział prac opisany w sekcji 1.4 oraz w [Dokumentacja-Koncowa.md](Dokumentacja-Koncowa.md) |
| DO-05 | Repozytorium, licencja i oświadczenie AI | Częściowo — GitHub obowiązkowy; widoczność, licencja i forma oświadczenia AI do ustalenia. Repozytorium publiczne ułatwia analizę kodu w GitHub i publikację obrazu w GHCR, ale wymaga bezwzględnego braku sekretów w historii |
| DO-06 | Wykorzystanie aplikacji w pracy inżynierskiej | Otwarte — zgoda promotora i prowadzącego; opis autorstwa, bo projekt przedmiotowy jest grupowy, a praca indywidualna |
| DO-07 | Zakres oceny dostępności | Kontrole startowe i uczelniana lista; cel WCAG 2.2 AA bez deklarowania zgodności |
| DO-08 | Własny temat projektu | Ustalone — dopuszczony |

Wzorzec z 2025 r. wymienia co najmniej pięć książek, przypisy, informację o AI i załączniki [S-05, s. 1 i 5]. Obecna bibliografia jest robocza i jeszcze nie spełnia tego wymagania. Przy analizie materiałów, opracowaniu wymagań i redakcji tej specyfikacji wykorzystano asystenta AI. Autor powinien sprawdzić treść i uzupełnić wymagane przez uczelnię oświadczenie zgodnie z rzeczywistym zakresem pomocy.

## 9. Podsumowanie

Specyfikacja definiuje HelpDesk z trzema rolami i procesem od zgłoszenia do rozwiązania. Przyjęto ograniczony zakres, sprawdzalne kryteria, kontrolę dostępu do obiektów oraz dostępny interfejs jako cel projektowy. Aplikacja ma pozostać prosta, ale od początku działa w kontenerze, jest budowana w CI i stosuje praktyki, których brak będą później wykrywać kontrole bezpieczeństwa. Dzięki temu może posłużyć jako wersja bazowa i obiekt badań w pracy inżynierskiej. Następne zadania to przesłanie opisu projektu, diagramy, makiety oraz szkielet repozytorium z CI. Wyniki implementacji i wnioski z testów zostaną dopisane po wykonaniu prac.

## 10. Źródła i materiały odniesienia

- **S-01.** „dokumentacja projektu.docx”, materiały przedmiotu w nadrzędnym folderze web apps. Podstawa układu, modeli, migracji, prototypów i opisu funkcji.
- **S-02.** „Projekt2019.pdf”, 38 stron: s. 3–14 koncepcja i wymagania; s. 15–24 scenariusze i diagramy; s. 25–35 prototypy i użyteczność; s. 36–38 wykonanie i publikacja.
- **S-03.** „Zarządzenie 2021-14_Dostępność_Rektor.pdf”, zarządzenie nr 14/2021 Rektora SWPW z 30.09.2021, 15 stron. Wytyczne cyfrowe s. 8–11, lista kontrolna s. 12.
- **S-04.** „D20190848Lj.pdf”, ustawa z 4.04.2019 o dostępności cyfrowej stron internetowych i aplikacji mobilnych podmiotów publicznych. Dostarczony plik opracowany 14.08.2023 na podstawie Dz.U. 2023 poz. 1440, 17 stron. Nie stanowi weryfikacji aktualnego prawa.
- **S-05.** „UkładPracyInżynierskiej_programowanie_2025.pdf”, udostępniony w kursie jako „Układ pracy dyplomowej – pomocny przy opracowywaniu projektu”, 5 stron: wymagania s. 1–2; interfejs s. 3; repozytorium i implementacja s. 4; bibliografia i załączniki s. 5.
- **S-06.** GLPI, oficjalny opis funkcji: https://www.glpi-project.org/en/features/ — dostęp 08.11.2026.
- **S-07.** Zammad, oficjalny opis funkcji: https://zammad.com/en/product/features — dostęp 08.11.2026.
- **S-08.** W3C, Web Content Accessibility Guidelines (WCAG) 2.2: https://www.w3.org/TR/WCAG22/ — dostęp 08.11.2026.
- **S-09.** „Plan-ostateczny-DevSecOps-2026-11-08.md”, plan pracy inżynierskiej autora, wersja 1.0 z 08.11.2026; niezatwierdzony przez promotora.

Bibliografię i sposób cytowania należy dostosować do wymagań prowadzącego oraz uzupełnić o dokumentację faktycznie użytych bibliotek. Spisy rysunków i kodu powstaną po dodaniu ilustracji i implementacji. Diagramy graficzne (SVG) i interaktywne makiety HTML są dołączone w katalogach `diagramy/` i `makiety/` (opis w `Diagramy.md` oraz `Makiety.md`).

## Historia wersji

| Wersja | Data | Zmiany |
| --- | --- | --- |
| 0.1 | 08.11.2026 | Pierwsza specyfikacja do konsultacji |
| 0.2 | 16.11.2026 | Ustalenia: własny temat, grupa dwuosobowa, lokalna demonstracja, układ 2025 jako materiał pomocniczy, GitHub obowiązkowy. Dodano: zespół i podział prac (1.4), priorytety MUST/SHOULD (2.10), WN-11–WN-13, DA-09–DA-10, informację o cookies, przygotowanie pod pracę inżynierską (6.4), testy T-17–T-19, etap kontenera |
| 0.3 | 16.11.2026 | Dostosowanie do planu pracy inżynierskiej: przepisana sekcja 6.4 (pięć kategorii kontroli, wersja bazowa, miejsca przyszłych wariantów, autorstwo i udział AI), kontener w MUST i w etapie 2, doprecyzowane WN-03, WN-11, WN-13, T-17, T-19, DO-05, DO-06; usunięte DAST, SBOM i podpisy z zakresu powiązań |
| 0.4 | 29.11.2026 | Domknięcie Etapu 1: dodane diagramy SVG i Mermaid (przypadki użycia, ERD, sekwencja) w `docs/Diagramy.md` i `docs/diagramy/` oraz interaktywne makiety ekranów E-02–E-05 i mobile 360 px (z przełącznikami kontrastu, większego tekstu, fokusu, pustego stanu i błędów walidacji) w `docs/Makiety.md` i `docs/makiety/makiety-helpdesk.html` |
