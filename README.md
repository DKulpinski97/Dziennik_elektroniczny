# Dziennik elektroniczny

Aplikacja webowa symulująca elektroniczny dziennik szkolny. Projekt portfolio, w którym ćwiczę i prezentuję umiejętności fullstack .NET developera. Gotowy jest panel administracyjny (użytkownicy, role, hierarchia uprawnień) oraz zmiana własnego hasła i podgląd własnych danych; moduły ucznia, klas i planu zajęć mają na razie tylko dane startowe i strukturę bazy.

## O projekcie

System zarządzania użytkownikami i rolami w środowisku szkolnym z wielopoziomową hierarchią uprawnień (SuperAdmin, Admin, Dyrektor, ViceDyrektor, Sekretarka, Nauczyciel, Rodzic, Uczeń). Projekt kładzie nacisk na bezpieczeństwo dostępu do danych i na rozdzielenie odpowiedzialności między warstwami aplikacji.

## Stack technologiczny

- **Backend:** ASP.NET Core MVC (.NET 10)
- **Baza danych:** MySQL, EF Core 9 (Pomelo.EntityFrameworkCore.MySql)
- **Uwierzytelnianie i autoryzacja:** ASP.NET Core Identity
- **Web API:** kontroler REST dla ról (`/api/role`), błędy w formacie ProblemDetails
- **Testy:** xUnit, Moq
- **Architektura:** podział na warstwy Domain / Application / Infrastructure / Controllers / Views

## Jak uruchomić projekt

**Wymagania:** .NET 10 SDK, MySQL Server (np. MariaDB z pakietu XAMPP), narzędzie `dotnet-ef`.

1. Sklonuj repozytorium.
2. Utwórz bazę i osobne konto dla aplikacji (jako administrator serwera MySQL, w miejsce `<hasło>` wpisz własne hasło):

   ```sql
   CREATE DATABASE IF NOT EXISTS dziennik CHARACTER SET utf8mb4;
   CREATE USER IF NOT EXISTS 'dziennik_app'@'localhost' IDENTIFIED BY '<hasło>';
   GRANT ALL PRIVILEGES ON dziennik.* TO 'dziennik_app'@'localhost';
   FLUSH PRIVILEGES;
   ```

3. Hasło do bazy nie jest zapisane w repozytorium: `appsettings.json` zawiera connection string bez hasła. Ustaw pełny connection string w User Secrets, w folderze projektu `Dziennik szkolny`:

   ```
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=dziennik;user=dziennik_app;password=<hasło>;SslMode=Preferred"
   ```

   User Secrets są wczytywane tylko w środowisku Development (profile `http` i `https` w `launchSettings.json` je ustawiają). W innym środowisku podaj connection string zmienną środowiskową `ConnectionStrings__DefaultConnection`. Bez hasła w sekretach aplikacja zgłosi błąd logowania do bazy (`Access denied ... using password: NO`).
4. Utwórz schemat bazy z migracji: `dotnet ef database update --project "Dziennik szkolny"` (narzędzie `dotnet ef` domyślnie działa w środowisku Development, więc czyta te same sekrety).
5. Uruchom aplikację: `dotnet run --project "Dziennik szkolny"`. Przy pierwszym starcie na pustej bazie aplikacja zasila ją danymi startowymi; przy kolejnych startach dane startowe nie są ponownie dodawane.
6. Zaloguj się jednym z kont demonstracyjnych (niżej).

## Konta demonstracyjne

Konta tworzone przez seed: `SuperAdmin`, `Admin`, `Dyrektor`, `ViceDyrektor`, `Sekretarka`, `Nauczyciel1`, `Nauczyciel2`, `Nauczyciel3`, `Rodzic1`, `Rodzic2`, `Rodzic3`. Wszystkie mają to samo hasło demonstracyjne (stała w `DaneStartowe.cs`, spełnia reguły siły hasła); aktualne dane są w pliku `Dane logowania do systemu.txt`. To konta wyłącznie pokazowe; w prawdziwym systemie konta administracyjne powinny być imienne (zob. niżej).

Konto `Nauczyciel1` ma role Nauczyciel i Rodzic, jest wychowawcą klas A i B, prowadzi polski i matematykę oraz jest opiekunem ucznia, więc na tym koncie widać wszystkie blokady zmiany ról i usuwania.

## Funkcjonalności

- Logowanie z przekierowaniem do strony, o którą użytkownik pierwotnie prosił (`ReturnUrl`, tylko adresy lokalne).
- Blokada konta po 5 nieudanych próbach na 5 minut; komunikat podaje godzinę końca blokady w czasie polskim.
- Zmiana własnego hasła: weryfikacja obecnego hasła, odrzucenie hasła takiego samego i niespełniającego reguł (komunikaty po polsku). Błędne obecne hasło liczy się do tej samej blokady co logowanie (5 prób, 5 minut); po jej przekroczeniu użytkownik jest wylogowywany i widzi na stronie logowania godzinę końca blokady. Po udanej zmianie sesja jest odświeżana, więc użytkownik pozostaje zalogowany.
- Podgląd własnych danych: dane konta, dane osobowe i posiadane role zalogowanego użytkownika.
- Panel administracyjny: dodawanie, edycja i usuwanie użytkowników oraz dodawanie, zmiana nazwy i usuwanie ról. Panel użytkowników jest dostępny dla SuperAdmina, Admina, Dyrektora i ViceDyrektora, a zarządzanie rolami tylko dla Admina.
- Hierarchiczny model uprawnień: użytkownik widzi i zarządza tylko osobami, których role są mu podporządkowane w hierarchii (widoczność: co najmniej jedna rola podległa, zarządzanie: wszystkie role podległe).
- Walidacja danych użytkownika: m.in. suma kontrolna numeru PESEL, telefon, unikalność loginu, e-maila i numeru PESEL.
- Reguły haseł: co najmniej 8 znaków, cyfra, mała i wielka litera oraz znak specjalny. Reguły są zapisane w jednym miejscu (`Domain/reguly/OgraniczeniaHasla.cs`) i używane przez konfigurację Identity, walidację i widoki.
- Reguły nazw ról: po przycięciu 2–50 znaków, słowa łączone bez spacji i pisane wielką literą (np. „it specjalista” daje „ItSpecjalista”), duplikaty odrzucane. Do limitu 50 znaków liczą się też spacje wewnątrz nazwy (przycinane są tylko brzegi), np. „a b” ma 3 znaki i daje „AB”. Role systemowe z danych startowych nie mogą być usunięte ani przemianowane. Nie można też usunąć roli, która uczestniczy w hierarchii poza relacją z rolą Admin, ani roli będącej jedyną rolą jakiegoś użytkownika.
- Web API ról dla Admina: lista zarządzanych ról, odczyt roli po Id, dodawanie i usuwanie roli z tymi samymi regułami co w panelu (opis w sekcji „Web API ról”).
- Reguła ostatniego administratora: nie można usunąć jedynego użytkownika z rolą Admin.
- Ochrona powiązań użytkownika: nie można usunąć użytkownika, który jest opiekunem ucznia, prowadzi przedmiot albo jest wychowawcą klasy. W edycji nie można odebrać roli Rodzic opiekunowi ucznia ani roli Nauczyciel nauczycielowi, który prowadzi przedmiot lub jest wychowawcą. Zmiana samych danych i dodawanie ról są dozwolone.

## Bezpieczeństwo

Celem było praktyczne zastosowanie zasad bezpiecznego dostępu do danych (broken access control, OWASP):

- kontrola dostępu na poziomie zasobu, nie tylko roli, przy podglądzie, edycji i usuwaniu użytkowników
- ochrona przed podniesieniem uprawnień: użytkownik nie przypisze roli spoza swojego zakresu
- ochrona przed CSRF: tokeny anty-CSRF weryfikowane globalnie (`AutoValidateAntiforgeryToken`) dla wszystkich żądań zmieniających dane (POST, PUT, PATCH, DELETE), czyli w panelu, na logowaniu, przy wylogowaniu i w Web API ról
- ciasteczka uwierzytelniania i anty-CSRF poza środowiskiem deweloperskim są przesyłane wyłącznie przez HTTPS (`SecurePolicy = Always`); w środowisku Development dopuszczono HTTP, aby można było testować lokalnie
- ochrona przed open redirect (`Url.IsLocalUrl` + `LocalRedirect`)
- blokada konta i wymagania siły hasła włączone w konfiguracji Identity

**Świadome kompromisy:**

- Komunikat o blokadzie konta ujawnia, że takie konto istnieje, i pozwala celowo zablokować cudze konto. To kompromis na rzecz czytelności dla użytkownika.
- Blokada po nieudanych próbach zmiany hasła wylogowuje tylko przeglądarkę, z której idą próby; sesja właściciela konta w innej przeglądarce nie jest przerywana, więc właściciel nie zauważa próby ataku, a zgadujący wypada z systemu. Uwierzytelnianie ciasteczkiem jest bezstanowe, więc skopiowane ciasteczko pozostaje ważne do wygaśnięcia sesji. Wylogowanie wszystkich sesji wymagałoby zmiany stempla zabezpieczeń, co wylogowałoby też właściciela konta.
- Konto `SuperAdmin` jest chronione przez hierarchię: żadna rola nim nie zarządza, a rolą `Admin` zarządza tylko `SuperAdmin`.
- Web API ról uwierzytelnia się ciasteczkiem, więc wywołania spoza przeglądarki (`curl`, narzędzia testowe) muszą dodatkowo obsłużyć token anty-CSRF (opis w sekcji „Web API ról”). Dla klientów nie-przeglądarkowych typowe jest uwierzytelnianie tokenem bearer, które nie wymaga ochrony CSRF; zmiana mechanizmu uwierzytelniania wykracza poza zakres tego projektu.
- Ochrona przed bezpośrednią edycją bazy danych jest poza zakresem aplikacji (wymaga dostępu do całego systemu); właściwą odpowiedzią są logi działań administratorów.

**Zasada kont administracyjnych.** Konta administracyjne powinny być oddzielone od kont codziennych, imienne (a nie wspólne), z rozdzieleniem obowiązków (`SuperAdmin` zarządza administratorami, `Admin` rolami szkolnymi) i z niezależnością awaryjną (reguła ostatniego administratora). Wspólne konta `Admin` i `SuperAdmin` w danych startowych są wyjątkiem demonstracyjnym.

## Web API ról

Kontroler `RoleApiController` (`/api/role`) udostępnia zarządzanie rolami przez REST. Wymaga zalogowania z rolą Admin (ciasteczko Identity `.AspNetCore.Identity.Application`). Żądania zmieniające dane (POST, DELETE) wymagają dodatkowo tokenu anty-CSRF w nagłówku `RequestVerificationToken`, ponieważ ochrona jest włączona dla całej aplikacji.

| Metoda | Adres | Opis | Odpowiedzi |
|---|---|---|---|
| GET | `/api/role` | lista ról, którymi zarządza zalogowany Admin | 200, 401 |
| GET | `/api/role/{id}` | rola po Id | 200, 404, 401 |
| POST | `/api/role` | dodanie roli, ciało: `{"nazwa":"it specjalista"}` | 201 (nagłówek `Location`, treść `{id, nazwa}`), 400, 409, 401 |
| DELETE | `/api/role/{id}` | usunięcie roli | 204, 400, 404, 409, 401 |

Zasady odpowiedzi:

- 401: brak uwierzytelnienia (bez ciasteczka). Inna rola niż Admin (np. SuperAdmin) dostaje 403, co wynika z atrybutu `[Authorize(Roles = Admin)]` i nie było sprawdzane ręcznie. Uwierzytelnianie jest sprawdzane przed tokenem anty-CSRF, więc żądanie bez sesji dostaje 401, nie 400.
- 400: nazwa nie spełnia reguł (2 do 50 znaków po przycięciu, pole wymagane); walidacja modelu zatrzymuje żądanie, zanim wykona się logika serwisu. Kod 400 zwraca też brak lub nieprawidłowy token anty-CSRF w żądaniu POST lub DELETE.
- 404: rola nie istnieje lub nie jest zarządzana przez zalogowanego Admina (rola spoza zakresu jest ukrywana, nie ujawniamy jej istnienia).
- 409: konflikt biznesowy (rola o takiej nazwie już istnieje, rola systemowa, rola będąca jedyną rolą użytkownika, rola w hierarchii).
- Nazwa roli jest normalizowana tak jak w panelu („it specjalista” daje `ItSpecjalista`, „NOWA” daje `Nowa`, „nowaRola” daje `NowaRola`); odpowiedź 201 zawiera nazwę faktycznie zapisaną.
- Błędy mają format ProblemDetails (RFC 9110).

Przykład wywołania (w PowerShellu `curl.exe`; wartość ciasteczka z przeglądarki, zakładka Application, po zalogowaniu jako Admin; nie zapisywać jej w repozytorium):

```
curl.exe -k -i -H "Cookie: .AspNetCore.Identity.Application=WARTOSC" https://localhost:7100/api/role
```

Ciasteczko wygasa po 5 minutach bezczynności. Zmiana ról użytkownika lub jego hasła przez administratora unieważnia sesję tego użytkownika, więc po takiej zmianie trzeba zalogować się ponownie i użyć nowej wartości ciasteczka. Zmiana własnego hasła przez formularz odświeża sesję i nie wymaga ponownego logowania.

Zapytania GET wymagają tylko ciasteczka. Zapytania POST i DELETE wymagają dodatkowo tokenu anty-CSRF. Token jest związany z zalogowanym użytkownikiem, więc trzeba go pobrać po zalogowaniu, ze strony dostępnej dla Admina (token z ekranu logowania jest anonimowy i po zalogowaniu daje 400). Przykład w PowerShellu na profilu `http` (`http://localhost:5009`); hasło konta Admin jest w pliku `Dane logowania do systemu.txt`:

```powershell
$b = "http://localhost:5009"
$r = Invoke-WebRequest "$b/Logowanie/Login" -SessionVariable s -UseBasicParsing
$t = [regex]::Match($r.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
Invoke-WebRequest "$b/" -Method Post -WebSession $s -UseBasicParsing -Body @{ LoginUzytkownika = 'Admin'; HasloUzytkownika = '<hasło>'; __RequestVerificationToken = $t }
$r2 = Invoke-WebRequest "$b/Admin/ZarzadzajRolami" -WebSession $s -UseBasicParsing
$t2 = [regex]::Match($r2.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
Invoke-RestMethod "$b/api/role" -Method Post -WebSession $s -ContentType 'application/json' -Headers @{ RequestVerificationToken = $t2 } -Body '{"nazwa":"test rola"}'
```

Token podawaj w parametrze `-Headers` przy każdym żądaniu. Nie zapisuj go w `$s.Headers`: nagłówki sesji są dodawane do każdego żądania, więc test „bez tokenu” również by go zawierał i przeszedłby niesłusznie.

Testy ręczne (`curl`, localhost, 11.11.2026), wykonane przed wprowadzeniem globalnej ochrony CSRF (żądania bez tokenu), wszystkie zgodne z oczekiwaniem w tamtym stanie:

| Przypadek | Wynik |
|---|---|
| POST `it specjalista` / `NOWA` / `nowaRola` | 201, zapisane `ItSpecjalista` / `Nowa` / `NowaRola` |
| POST ` a ` / pusta nazwa | 400 (walidacja `NoweDaneRoli`), rola nie powstaje |
| POST duplikat (także `ITSPECJALISTA`) | 409 „Rola o takiej nazwie już istnieje.” |
| GET rola po Id / nieistniejący Id / rola poza zakresem Admina | 200 / 404 / 404 |
| DELETE roli | 204; ponownie ten sam Id: 404 |
| DELETE roli systemowej | 409 „Nie można usunąć roli, która jest systemowa.” |
| DELETE roli będącej jedyną rolą użytkownika | 409 „Nie można usunąć roli, która jest jedyną rolą użytkownika.” |
| dowolne żądanie bez ciasteczka | 401 |

Testy ręczne po wprowadzeniu ochrony CSRF (PowerShell, profil `http`, 09.12.2026):

| Przypadek | Wynik |
|---|---|
| POST `/api/role` z sesją i tokenem w nagłówku | 201, rola zapisana (`test rola` daje `TestRola`) |
| POST `/api/role` z sesją, bez tokenu | 400 |
| DELETE `/api/role/{id}` z sesją i tokenem | rola usunięta, odpowiedź bez treści |
| ten sam DELETE ponownie | 404 |
| POST `/api/role` bez sesji (bez ciasteczek) | 401 (uwierzytelnianie przed tokenem) |
| POST `/Logowanie/Wyloguj` z sesją, bez tokenu | 400 |

## Architektura

Podział na warstwy (Domain, Application, Infrastructure) inspirowany Clean Architecture, z rozdzieleniem logiki biznesowej od kontrolerów oraz wzorcem Unit of Work do zarządzania transakcjami. Niektóre uproszczenia zastosowano świadomie, aby projekt pozostał czytelny jako materiał demonstracyjny. Największe z nich: ASP.NET Core Identity (`LoginUzytkownika`) jest używane bezpośrednio w Domain i Application zamiast własnego modelu użytkownika mapowanego w Infrastructure, więc zależności nie są w pełni odwrócone; w jednym projekcie, z Identity jako podstawą logowania, uznałem to za rozsądny kompromis.

## Dane startowe

Przy starcie aplikacja sprawdza, czy w bazie są użytkownicy. Jeśli ich nie ma, w jednej transakcji zasila bazę rolami systemowymi, hierarchią uprawnień, kontami demonstracyjnymi, klasami, uczniami, przedmiotami i planem zajęć; błąd w trakcie cofa całość, więc kolejny start spróbuje ponownie. Jeśli użytkownicy już istnieją, dane startowe nie są dodawane, więc zmiany wprowadzone w panelu (usunięte konta, zmienione role) nie są cofane przy restarcie. Skutek: nowe dane startowe dodane w kodzie trafiają tylko do świeżej bazy (`dotnet ef database drop`, potem `update`).

## Hierarchia ról

Kto kim zarządza (relacje przechowywane w bazie jako para rola zarządzająca → rola zarządzana):

| Rola | Może zarządzać rolami |
|---|---|
| SuperAdmin | Admin |
| Admin | Dyrektor, ViceDyrektor, Sekretarka, Nauczyciel, Rodzic |
| Dyrektor | Sekretarka, Nauczyciel, Rodzic |
| ViceDyrektor | Sekretarka, Nauczyciel, Rodzic |
| Sekretarka | Uczeń, Rodzic |
| Nauczyciel, Rodzic, Uczeń | nikim |

Szczegółowy opis jest w pliku `Hierarchia.txt` w katalogu głównym repozytorium.

## Testy

Testy jednostkowe (xUnit, Moq) obejmują walidację danych użytkownika (w tym siłę hasła i PESEL) oraz serwis zarządzania rolami: zmianę nazwy, dodawanie (wykrywanie duplikatów, normalizacja nazwy, granice długości 2 i 50 znaków) i usuwanie (odmowy: rola nieistniejąca, systemowa, mająca powiązania w hierarchii, jedyna rola użytkownika). Testy stanowe (styl Chicago) obsługi użytkownika i zmiany własnego hasła działają na bazie SQLite w pamięci z prawdziwym `UserManager`; zmiana hasła ma testy złego obecnego hasła, takiego samego hasła, każdej z reguł siły hasła, licznika i blokady konta (także odrzucenia poprawnego hasła podczas blokady), zerowania licznika po udanej zmianie oraz zmiany hasza hasła. Web API ról sprawdzono ręcznie (tabela w sekcji „Web API ról”); nie ma testów automatycznych kontrolera.

## Znane ograniczenia

- Reguły ochrony powiązań użytkownika (opiekun, przedmiot, wychowawca) oraz reguła ostatniego administratora są zapisane w kontrolerze i nie mają testów jednostkowych.
- Rola Sekretarka nie ma jeszcze dostępu do panelu użytkowników; jej panel (zarządzanie Uczniem i Rodzicem) jest planowany, na stronie głównej widzi na razie pusty panel.
- Logowanie błędów (`ILogger`) jest tylko w obsłudze użytkownika; brak logów działań administratorów i odmów.
- Brak testów dla reguł widoczności i zarządzania (Any/All) oraz dla usuwania ról powiązanych z hierarchią.
- Panel nie pozwala tworzyć relacji hierarchii między rolami; powstają one tylko z danych startowych.
- Po zmianie hasła lub ról użytkownika przez administratora jego sesja jest unieważniana (przy zmianie własnego hasła sesja jest odświeżana, więc użytkownik zostaje zalogowany); walidacja stempla zabezpieczeń odbywa się przy każdym żądaniu, co dodaje zapytania do bazy (kompromis na korzyść bezpieczeństwa w projekcie demonstracyjnym).
- Dane startowe, w tym konta demonstracyjne ze wspólnym hasłem, są dodawane do każdej pustej bazy, w każdym środowisku (także produkcyjnym); aktualizacja bazy po zmianie danych startowych wymaga jej odtworzenia.
- Web API ról nie ma testów automatycznych (tylko ręczne zapytania `curl` i PowerShell); odpowiedź 403 dla roli innej niż Admin wynika z atrybutu autoryzacji i nie była sprawdzana ręcznie.

## Planowane dalsze prace

**Techniczne:**
- testy Any/All i usuwania ról z bazą w pamięci
- logi działań administratorów i odmów dostępu
- ujednolicenie sprawdzania powiązań użytkownika (opiekun, przedmiot, wychowawca) w jednym miejscu dla edycji i usuwania oraz przeniesienie tych reguł do serwisu z testami jednostkowymi

**Funkcjonalne:**
- panel Sekretarki: zarządzanie Uczniem i Rodzicem
- dodanie ucznia, klas i łączenie nauczycieli z klasami
- plan zajęć

## Zrzuty ekranu

Wszystkie zrzuty pochodzą z danych demonstracyjnych.

### Logowanie i strony główne według ról

![Ekran logowania](docs/zrzuty/ekran-logowania.png)
*Ekran logowania.*

![Strona główna Admina](docs/zrzuty/index-admin.png)
*Strona główna Admina: panel administratora z zarządzaniem rolami i użytkownikami.*

![Strona główna Dyrektora](docs/zrzuty/index-dyrektor-vice-dyrektor.png)
*Strona główna Dyrektora (identycznie ViceDyrektora): zarządzanie użytkownikami bez zarządzania rolami.*

![Strona główna użytkownika z rolami Nauczyciel i Rodzic](docs/zrzuty/index-nauczyciel-rodzic.png)
*Użytkownik z dwiema rolami widzi panele obu.*

![Strona główna Nauczyciela](docs/zrzuty/index-nauczyciel.png)
*Strona główna Nauczyciela.*

![Strona główna Rodzica](docs/zrzuty/index-rodzic.png)
*Strona główna Rodzica.*

### Zarządzanie rolami (Admin)

![Menu ról](docs/zrzuty/menu-roli.png)
*Lista ról systemowych i pozostałych.*

![Zarządzanie rolami](docs/zrzuty/menu-zarzadzania-rolami.png)
*Dodawanie, zmiana nazwy i usuwanie ról spoza systemowych, z podpowiedzią reguł nazw.*

### Zarządzanie użytkownikami

![Lista użytkowników widziana przez Admina](docs/zrzuty/menu-zarzadzania-uzytkownikem-admin.png)
*Widok Admina: wśród pracowników widoczni są także Dyrektor i ViceDyrektor.*

![Lista użytkowników widziana przez Dyrektora](docs/zrzuty/menu-zarzadzania-uzytkownikem-dyrektor.png)
*Widok Dyrektora: tylko role mu podległe, bez Dyrektora, ViceDyrektora i Admina.*

![Dodawanie użytkownika](docs/zrzuty/dodawanie-uzytkownika.png)
*Dodawanie użytkownika; lista ról zawiera tylko role, którymi zalogowany użytkownik może zarządzać.*

![Edycja użytkownika](docs/zrzuty/edycja-uzytkownika.png)
*Edycja użytkownika z opcjonalną zmianą hasła i zaznaczonymi rolami.*

![Blokada zmiany roli](docs/zrzuty/przykladowy-blad-edycji-uzytkownika.png)
*Ochrona powiązań: nie można odebrać roli Rodzic opiekunowi ucznia. Formularz zostaje na ekranie, a zaznaczenie ról jest zachowane.*

### Własne dane i zmiana hasła

![Podgląd własnych danych](docs/zrzuty/podglad-wlasnych-danych.png)
*Podgląd własnych danych: konto, dane osobowe i posiadane role (Nauczyciel i Rodzic).*

![Formularz zmiany hasła](docs/zrzuty/formularz-zmiany-hasla.png)
*Formularz zmiany hasła: przełączniki Pokaż/Ukryj działają osobno dla każdego pola, reguły hasła są pod polem nowego hasła.*

![Odrzucone słabe hasło](docs/zrzuty/odrzucone-slabe-haslo.png)
*Odrzucone słabe hasło: komunikat z brakującymi regułami, pola haseł są czyszczone.*

![Ekran logowania po blokadzie](docs/zrzuty/ekran-logowania-po-blokadzie.png)
*Po pięciu błędnych próbach zmiany hasła: wylogowanie i komunikat z godziną końca blokady.*
