# TransitRadar – kompendium projektu

Jeden plik z całą wiedzą o projekcie: **co trzeba było zrobić** (zadanie i punktacja), **wiedza potrzebna do zrozumienia** (pojęcia z backendu, frontendu, testów i mikrofrontendów), **jak to działa w praktyce** (przepływy żądań), **jak to zostało zrobione** (realizacja punkt po punkcie, z plikami) i **o co może zapytać prowadzący**.

Zadanie: *Trójmiejski Radar Komunikacyjny ZTM i Spersonalizowany Monitor Przesiadkowy „TransitRadar”*, Realizacja Aplikacji Internetowych 2026/27, prowadzący Tomasz Goluch. Ścieżki plików są względne wobec folderu `TransitRadar/`.

| Część | Zawartość | Kiedy czytać |
|---|---|---|
| **I. Zadanie** | cel, dane ZTM, model domenowy, wszystkie wymagania z punktacją i statusem | najpierw, żeby wiedzieć, za co są punkty |
| **II. Wiedza** | teoria: Clean Architecture, CQRS, JWT, CORS, EF Core, React, Zustand, TanStack, Leaflet, Vue, testy | żeby rozumieć, a nie tylko wiedzieć, gdzie co leży |
| **III. Jak to działa** | przepływy krok po kroku: logowanie, mapa, dodanie punktu, śledzenie pojazdu | żeby umieć opowiedzieć działanie aplikacji |
| **IV. Jak to zrobić od zera** | kolejność pracy i polecenia | gdybyś miał powtórzyć projekt albo go rozbudować |
| **V. Realizacja** | szczegółowy opis implementacji każdego wymagania, uruchamianie, testy, Docker, problemy | do przeglądania razem z kodem |
| **VI. Mikrofrontendy** | pełna notatka techniczna bonusu MFE | przed pytaniami o MFE |
| **VII. Obrona** | pytania i odpowiedzi z całego projektu, ściąga plików | dzień przed oddaniem |

---

# CZĘŚĆ I. ZADANIE – CO TRZEBA BYŁO ZROBIĆ

## I.1 Cel i problem biznesowy

Aplikacja ma być spersonalizowanym monitorem komunikacji miejskiej Trójmiasta. Zadanie wymienia cztery problemy, które projekt musi rozwiązać, i każdemu odpowiada konkretny mechanizm:

| Problem z treści zadania | Mechanizm, który go rozwiązuje | Część |
|---|---|---|
| Ponad 2500 przystanków i setki pojazdów naraz zawieszają przeglądarkę | mapa pobiera tylko to, co widać (**Viewport BBox**), a przy dużym oddaleniu nie pobiera nic (**Zoom Cutoff**) | 5 |
| Ciężki plik `stops.json` pobierany przy każdym żądaniu zapycha łącze i grozi blokadą IP | serwer trzyma dane ZTM w **dwupoziomowym cache** (RAM + plik), 24 h dla przystanków, 15 s dla GPS | 3 |
| Pasażer nie potrzebuje całego miasta, tylko swoich przystanków i linii | **punkty przesiadkowe** (Watchpoints) z filtrem linii i własnym progiem opóźnienia | 3, 4 |
| Tablica odjazdów nie jest powiązana z pozycją pojazdu na mapie | **śledzenie pojazdu**: klik w kurs centruje mapę na autobusie | bonus |

Wymagany stos:

- **frontend:** React 19, Vue 3.5+ albo Svelte 5, TypeScript i Vite. Angular jest zabroniony.
- **backend:** .NET 8/9+ albo Node.js z TypeScriptem.

**Wybrany wariant A:** .NET 8 + React 19, z mapą jako mikrofrontendem w Vue 3.5.

## I.2 Zewnętrzne dane ZTM Gdańsk

| Zasób | Co zawiera | Wymagane buforowanie |
|---|---|---|
| `stops.json` (ckan) | słownik wszystkich słupków przystankowych: `stopId`, `stopName`, `stopDesc`, `stopLat`, `stopLon`. Kilka MB, klucze są datami rozkładu | **TTL 24 h** |
| `delays?stopId={id}` (ckan2) | estymowane odjazdy z przystanku: `routeId`, `headsign`, `theoreticalTime`, `estimatedTime`, `delayInSeconds` (może być ujemne), `vehicleCode`, `vehicleId` | (krótko) |
| `gpsPositions?v=2` (ckan2) | pozycje pojazdów: `vehicleId`, `vehicleCode`, `routeShortName`, `headsign`, `lat`, `lon`, `speed`, `direction`, `delay` | **TTL 10–15 s** |

W trakcie pracy okazało się, że dwa z tych adresów nie działają tak, jak opisuje zadanie. Projekt ma więc adresy zapasowe, opisane w części V, §12.

## I.3 Model domenowy z zadania

- **User:** `Id` (Guid), `UserName` (obiekt wartości), `PasswordHash`, `LastLogonDate`, kolekcja `Watchpoints`.
- **Watchpoint** (obserwowany punkt przesiadkowy):
  - `Id`, `UserId`, `StopId` (np. 2019),
  - `CustomLabel` (np. „Powrót z Wydziału ETI”),
  - `GeoCoordinates` (obiekt wartości),
  - `DelayThreshold` (obiekt wartości, np. 180 s),
  - `FilteredLines` (np. `["199","149","6"]`).
- **Obiekty wartości** są niezmienne i porównywane po wartościach (w C# `record`):
  - `UserName`: 3–50 znaków, obcięte białe znaki, małe litery,
  - `GeoCoordinates`: Lat ∈ [54.10, 54.80], Lon ∈ [18.20, 19.00],
  - `DelayThreshold`: 0–3600 s, z metodą `IsExceededBy(int actualDelaySeconds)`.

## I.4 Wszystkie wymagania z punktacją i statusem

Legenda: ✅ zrobione i sprawdzone (testem albo ręcznie). Kolumna „Gdzie” wskazuje najważniejszy plik, a pełną mapę zawiera część V, §14.

### Część 1 – Bezpieczeństwo, JWT, CORS, Swagger (15 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 4 | `POST /api/auth/register`: hasło haszowane z solą (`IPasswordHasher<User>`), istniejący login → **409**, za krótkie hasło → **400** | ✅ | `Application/Auth/Commands/RegisterUserCommand.cs` |
| 4 | `POST /api/auth/login`: token JWS **HS256**, klucz z **User Secrets**, claimy `sub`, `unique_name`, `exp` | ✅ | `Infrastructure/Security/AuthServices.cs` |
| 4 | endpointy punktów chronione `[Authorize]`, CORS dla `http://localhost:5173` z nagłówkiem `Authorization` | ✅ | `Api/Program.cs`, `Api/Controllers/WatchpointsController.cs` |
| 3 | `/swagger` z definicją **`BearerAuth`** i przyciskiem Authorize | ✅ | `Api/Program.cs` |

### Część 2 – Clean Architecture, VO, CQRS, DTO, ORM (20 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 5 | warstwy Domain / Application / Infrastructure / Api, Domain bez frameworka, min. 2 obiekty wartości z walidacją w konstruktorze | ✅ (4 VO) | `TransitRadar.Domain/**` |
| 5 | CQRS: komendy (`Register`, `Login`, `Create`/`Update`/`DeleteWatchpoint`) oddzielone od zapytań (`GetMapViewport`, `GetUserWatchpointsWithLiveDelays`), cienkie kontrolery z Mediatorem | ✅ | `Application/*/Commands`, `*/Queries`, `Api/Controllers` |
| 5 | żadnej encji w odpowiedzi API, DTO, automatyczne mapowanie, spłaszczenie VO | ✅ | `Application/DTOs`, `Application/Mappings` |
| 5 | trwała baza przez ORM za interfejsem repozytorium (`IUserRepository`, `IWatchpointRepository`) | ✅ (EF Core + SQLite) | `Infrastructure/Persistence/**` |

### Część 3 – Agregator ZTM, cache, BBox, CRUD (15 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 5 | cache przystanków 24 h, GPS 10–15 s (RAM / plik) | ✅ (24 h RAM + plik, 15 s) | `Infrastructure/Ztm/CachedZtmDataProvider.cs` |
| 5 | `GET /api/ztm/viewport?minLat&maxLat&minLon&maxLon` zwraca tylko obiekty w prostokącie | ✅ | `Application/Ztm/Queries/GetMapViewportQuery.cs` |
| 5 | CRUD `/api/watchpoints`, dashboard łączy punkty z odjazdami na żywo, filtruje po liniach i ustawia `isAlertExceeded` | ✅ | `Application/Watchpoints/**` |

### Część 4 – SPA, routing, stan (15 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 5 | typowane komponenty, **multikomponent**: rodzic + min. 2 potomków, Props Down / Callbacks Up i projekcja treści (`children`) | ✅ | `web/src/components/watchpoints/WatchpointBoard.tsx` |
| 3 | routing SPA (React Router v7): `/login`, `/radar`, `/my-watchpoints` | ✅ | `web/src/App.tsx` |
| 7 | JWT w Zustand + `localStorage`, centralny `apiFetch` z Bearer i **auto-wylogowaniem przy 401**, `useQuery`, `useMutation` z `invalidateQueries` | ✅ | `web/src/stores/authStore.ts`, `web/src/api/apiClient.ts`, `web/src/hooks/useZtmWatchpoints.ts` |

### Część 5 – Mapa OSM, BBox, Zoom Cutoff (15 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 5 | przystanki i pojazdy jako znaczniki z popupami; z popupu przystanku można go dodać do obserwowanych albo zobaczyć odjazdy | ✅ | `web/src/components/map/RadarMap.tsx`, remote `RadarMapWidget.vue` |
| 5 | `moveend` / `zoomend` → narożniki widoku → TanStack Query → `/api/ztm/viewport` | ✅ | `web/src/components/map/MapViewportListener.tsx`, `hooks/useMapViewport.ts` |
| 5 | przy zoomie < 14 brak zapytań (`enabled: zoom >= 14`), ukryte znaczniki i komunikat „Mapa jest zbyt oddalona – przybliż ją do widoku dzielnicy…” | ✅ | `web/src/hooks/useMapViewport.ts` |

### Część 6 – Hooki, dyrektywa / Callback Ref, tabele, Tailwind (10 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 3 | własny hook `use*` w `src/hooks/` | ✅ | `web/src/hooks/useMapViewport.ts` i inne |
| 3 | Callback Ref z funkcją czyszczącą (React 19) albo dyrektywa (Vue), która wyróżnia kursy ponad progiem | ✅ (oba: ref w React, `v-delay-badge` w Vue) | `web/src/hooks/useDelayHighlightRef.ts`, `remote/src/directives/vDelayBadge.ts` |
| 4 | TanStack Table z sortowaniem i filtrem tekstowym, Tailwind, układ Split-View | ✅ | `web/src/components/departures/DeparturesTable.tsx`, `pages/RadarPage.tsx` |

### Część 7 – Testy (10 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| 3 | xUnit: test VO, test integracyjny 401 bez tokena / 200 z tokenem | ✅ (32 testy) | `TransitRadar.Tests/*` |
| 3 | Vitest: test hooka (`isZoomCutOff`), test komponentu (props + interakcja) | ✅ (host 23, remote 12) | `web/src/hooks/useMapViewport.spec.ts`, `WatchpointCard.spec.tsx` |
| 4 | Playwright + Page Object Model (bez `expect` w klasie POM), scenariusz logowanie → dodanie przystanku → tabela | ✅ (5 testów) | `web/e2e/pages/RadarPage.ts`, `web/e2e/radar.spec.ts` |

### Część 8 – Bonusy (25 pkt)

| Pkt | Wymaganie | Status | Gdzie |
|---|---|---|---|
| +5 | śledzenie pojazdu: klik kursu → mapa centruje się na GPS, strzałka kierunku, prędkość, odświeżanie co 10–15 s | ✅ | `web/src/components/map/TrackedVehicleLayer.tsx` |
| +5 | `docker compose up` uruchamia cały stos | ✅ (api + remote + web) | `docker-compose.yml` |
| +15 | Micro-Frontends (Vite Module Federation) wg sekcji 7 zadania | ✅ (React host + Vue remote) | `transit-remote-vue/`, `web/src/mfe/` |

**Razem: 100 + 25 = 125 pkt.**

## I.5 Wymagane grupy testów (sekcja 5 zadania)

| Nazwa z zadania | Co ma sprawdzać | Plik w projekcie |
|---|---|---|
| `ValueObjectsAndCqrsTests` | zakresy `GeoCoordinates`, progi `DelayThreshold`, filtrowanie BBox | `TransitRadar.Tests/ValueObjectsAndCqrsTests.cs` |
| `AuthAndWatchpointsApiTests` | register → login → `GET /api/watchpoints` (401 bez tokena, 200 z tokenem) | `TransitRadar.Tests/AuthAndWatchpointsApiTests.cs` |
| `useMapViewport.spec.ts` | odcięcie przy zoomie < 14, aktualizacja BBox | `transit-radar-web/src/hooks/useMapViewport.spec.ts` |
| `WatchpointCard.spec.tsx` | nazwa przystanku, odjazdy, ostrzeżenie, emisja usunięcia/edycji | `transit-radar-web/src/components/watchpoints/WatchpointCard.spec.tsx` |
| `e2e/radar.spec.ts` + `e2e/pages/RadarPage.ts` | test przeglądarkowy z POM | `transit-radar-web/e2e/` |

## I.6 Miejsca, w których projekt świadomie odbiega od treści zadania

Warto je znać, bo prowadzący może o nie zapytać.

| Treść zadania | W projekcie | Dlaczego |
|---|---|---|
| `--template react-swc-ts` | `react-ts` + ręcznie podmieniona wtyczka na `@vitejs/plugin-react-swc` | aktualny `create-vite` usunął ten szablon |
| `@originjs/vite-plugin-federation` | `@module-federation/vite` | originjs nie wspiera Vite 8 |
| `stops.json` z hosta `ckan` | najpierw `ckan`, a gdy nie odpowiada, `ckan2/stops?date=` | host `ckan` nie odpowiadał |
| `delays?stopId=` | najpierw `delays`, a przy 404 `departures?stopId=` | `delays` zwracało 404 |
| przykład `VueRadarHost` z zadania montuje mapę od nowa przy każdej zmianie propsów | jeden `mount` i `update()` przez Pinię | mapa nie traci pozycji ani popupów |
| hasło → „bcrypt / `IPasswordHasher`” | `PasswordHasher<User>` (PBKDF2) | to wariant dla .NET wskazany w zadaniu |
| osobny kontener bazy | brak | zadanie wymaga go tylko dla MongoDB/PostgreSQL, a SQLite to plik w wolumenie |

---

# CZĘŚĆ II. WIEDZA – POJĘCIA, KTÓRE TRZEBA ROZUMIEĆ

Każde pojęcie jest opisane w ten sam sposób: **czym jest**, **po co** i **jak wygląda w tym projekcie**.

## II.1 Backend (.NET 8, ASP.NET Core)

### Potok żądania (middleware pipeline)

ASP.NET Core przepuszcza każde żądanie HTTP przez łańcuch *middleware*. Każdy element może coś zrobić przed następnym i po nim albo przerwać łańcuch. **Kolejność ma znaczenie**: uwierzytelnianie musi być przed autoryzacją, a CORS przed nimi oboma, żeby odpowiedź na preflight miała nagłówki CORS. W `TransitRadar.Api/Program.cs`:

```
UseExceptionHandler → UseSwagger → UseHttpsRedirection → UseCors → UseAuthentication → UseAuthorization → MapControllers
```

### Wstrzykiwanie zależności (DI)

Klasy nie tworzą swoich zależności przez `new`, tylko dostają je w konstruktorze, a kontener DI decyduje, jaką implementację podać. Dzięki temu warstwa Application zna tylko interfejs `IUserRepository`, a w testach można podać fałszywą implementację. Każda warstwa ma własną metodę rejestracji: `AddApplication()` (MediatR, AutoMapper) i `AddInfrastructure()` (EF, repozytoria, JWT, klient ZTM).

### Clean Architecture

Kod jest podzielony na warstwy, a **zależności wskazują tylko do środka**:

```
           ┌────────────────────────────┐
           │ Api (kontrolery, Program)  │──┐
           └────────────┬───────────────┘  │
                        ▼                  ▼
           ┌────────────────────────┐  ┌──────────────────────────────┐
           │ Application (CQRS, DTO)│◄─│ Infrastructure (EF, JWT, ZTM)│
           └────────────┬───────────┘  └──────────────┬───────────────┘
                        ▼                             │
           ┌────────────────────────┐                 │
           │ Domain (encje, VO,     │◄────────────────┘
           │ interfejsy repozytoriów)│
           └────────────────────────┘
```

- **Domain** to reguły biznesowe, bez żadnego pakietu NuGet. Nie wie, że istnieje HTTP ani baza.
- **Application** to przypadki użycia (komendy i zapytania). Definiuje *czego* potrzebuje, np. `IZtmDataProvider`, ale nie *jak* to działa.
- **Infrastructure** to szczegóły techniczne: EF Core, haszowanie, JWT, HTTP do ZTM. Implementuje interfejsy z warstw wewnętrznych.
- **Api** to cienka warstwa HTTP.

Kluczowa sztuczka to **odwrócenie zależności**. Interfejs repozytorium leży w Domain, a implementacja w Infrastructure. Bazę można wymienić, np. SQLite na PostgreSQL, bez dotykania logiki. Kierunki zależności pilnuje kompilator, bo wynikają z referencji między projektami ze skryptu inicjalizacyjnego.

### Obiekty wartości (Value Objects)

Obiekt **bez tożsamości**, definiowany wyłącznie przez swoje wartości. Dwa obiekty `GeoCoordinates(54.37, 18.61)` są sobie równe. Ma trzy cechy:

1. **niezmienność**: tylko `get`, bez setterów,
2. **walidacja w konstruktorze**: nie da się utworzyć niepoprawnego obiektu,
3. **porównanie strukturalne**: w C# daje je za darmo `record`.

```csharp
public sealed record DelayThreshold
{
    public int Seconds { get; }

    public DelayThreshold(int seconds)
    {
        if (seconds < 0 || seconds > 3600)
            throw new DomainValidationException(...);
        Seconds = seconds;
    }

    public bool IsExceededBy(int actualDelaySeconds) => actualDelaySeconds > Seconds;
}
```

Zysk: walidacja jest w **jednym** miejscu, a nie rozsiana po kontrolerach. Każdy `Watchpoint` ma z definicji poprawny próg. Logika „czy opóźnienie przekracza próg” należy do domeny, a nie do kontrolera.

### Encja

Obiekt **z tożsamością** (`Id`), np. `User` i `Watchpoint`. Dwa punkty z identycznymi polami, ale różnym `Id`, to różne punkty. Encje w projekcie mają **zachowania** (`Rename`, `ChangeDelayThreshold`, `IsLineObserved`) zamiast publicznych setterów, więc stan zmienia się tylko przez metody, które pilnują reguł.

### CQRS i Mediator

**CQRS** (Command Query Responsibility Segregation) rozdziela operacje zmieniające stan (**Command**) od operacji odczytu (**Query**). Każda operacja to osobna klasa z osobnym handlerem. Nie ma jednego wielkiego „serwisu od wszystkiego”.

**Mediator** (biblioteka MediatR) to pośrednik. Kontroler nie zna handlera, tylko wysyła obiekt żądania:

```csharp
public async Task<IActionResult> GetMine(CancellationToken ct) =>
    Ok(await _mediator.Send(new GetUserWatchpointsWithLiveDelaysQuery(User.GetUserId()), ct));
```

MediatR na podstawie typu (`IRequest<T>`) znajduje `IRequestHandler<GetUserWatchpointsWithLiveDelaysQuery, ...>`. Kontroler jest **cienki**: nie ma w nim logiki, walidacji ani `try/catch`.

Po co: każdy przypadek użycia jest mały, ma jedną odpowiedzialność i da się go przetestować bez HTTP. W `ValueObjectsAndCqrsTests` handlery są wywoływane bezpośrednio z fałszywymi repozytoriami.

### DTO i AutoMapper

**DTO** (Data Transfer Object) to kontrakt HTTP, czyli to, co faktycznie wychodzi w JSON-ie. Encje nigdy nie są zwracane, z trzech powodów:

- wyciek danych: `PasswordHash` nie może wyjść poza serwer,
- obiekty wartości trzeba spłaszczyć: `Coordinates.Lat` → `lat`,
- zmiana encji nie może psuć API.

**AutoMapper** robi to mapowanie na podstawie profilu (`TransitRadarMappingProfile`). Test `MappingProfile_IsValid` (`AssertConfigurationIsValid`) wykrywa pole, o którym zapomniano.

### EF Core (ORM)

**ORM** (Object-Relational Mapper) tłumaczy obiekty C# na tabele SQL. Najważniejsze elementy w projekcie:

- `DbContext` to sesja z bazą, a `DbSet<User>` to tabela,
- `IEntityTypeConfiguration` to konfiguracja mapowania w osobnych klasach (*Fluent API*), dzięki czemu Domain nie ma atrybutów EF,
- **`HasConversion`** zapisuje VO jako zwykłą kolumnę (`DelayThreshold` → `int`),
- **`ComplexProperty`** (EF 8) zapisuje VO z wieloma polami jako kilka kolumn tej samej tabeli (`GeoCoordinates` → `Lat`, `Lon`),
- **`ValueComparer`** jest potrzebny, gdy kolumna przechowuje listę jako tekst. EF musi wiedzieć, jak porównać listy, żeby wykryć zmianę,
- **migracje** to wersjonowany schemat bazy w kodzie. `dotnet ef migrations add` generuje plik, a `Database.Migrate()` stosuje go przy starcie.

### Repozytorium

Interfejs kolekcji obiektów domenowych (`FindByUserAsync`, `AddAsync`...), który ukrywa, skąd dane pochodzą. Application woła `IWatchpointRepository`, nie wiedząc nic o EF. Testy używają `InMemoryRepositories`.

### Haszowanie haseł

Hasła **nie szyfruje się**, bo szyfr da się odwrócić, tylko **haszuje** funkcją jednokierunkową z **solą** (losowym dodatkiem dla każdego hasła). Sól sprawia, że dwa takie same hasła mają różne skróty, a gotowe tablice skrótów (rainbow tables) stają się bezużyteczne. `PasswordHasher<User>` z ASP.NET Core Identity używa **PBKDF2** z wieloma iteracjami, czyli celowo wolnego algorytmu, żeby zgadywanie było drogie. Sól i parametry są zapisane w tym samym stringu skrótu.

### JWT (JSON Web Token)

Token ma trzy części w Base64URL, oddzielone kropkami:

```
header.payload.signature
{"alg":"HS256","typ":"JWT"} . {"sub":"…","unique_name":"student","exp":…} . HMAC-SHA256(header.payload, klucz)
```

- **Payload nie jest zaszyfrowany**, każdy może go odczytać. Nie wolno tam wkładać sekretów.
- **Podpis** (JWS) gwarantuje, że nikt nie zmienił treści. Serwer liczy HMAC ponownie swoim kluczem i porównuje. Test „podrobiony podpis → 401” to sprawdza.
- **HS256** to algorytm symetryczny: ten sam klucz podpisuje i weryfikuje. Dlatego klucz jest sekretem w **User Secrets**, a nie w `appsettings.json` w repozytorium.
- Claimy w projekcie: `sub` (Id użytkownika), `unique_name` (login), `exp` (wygaśnięcie), `iss`, `aud`, `jti`, `iat`.
- **Bezstanowość**: serwer nie pamięta sesji. Każde żądanie niesie token w nagłówku `Authorization: Bearer <token>`, a middleware JwtBearer sprawdza podpis, `exp`, `iss` i `aud`.
- `MapInboundClaims = false` sprawia, że .NET nie zamienia `sub` na długie URI Microsoftu, więc `User.GetUserId()` czyta `sub` wprost.

### User Secrets

Plik JSON poza folderem projektu (w profilu użytkownika), powiązany z projektem przez `UserSecretsId` w `.csproj`. Konfiguracja .NET czyta go w trybie Development tak samo jak `appsettings.json`. W Dockerze ten sam klucz przychodzi ze zmiennej środowiskowej `JwtAuthentication__Key`, bo `__` to separator sekcji.

### CORS

Przeglądarka blokuje skryptowi z originu A (`http://localhost:5173`) odczyt odpowiedzi z originu B (`https://localhost:7081`), chyba że B na to pozwoli nagłówkami `Access-Control-Allow-*`. Origin to schemat, host i port, więc inny port oznacza inny origin.

Żądanie z nagłówkiem `Authorization` albo z `Content-Type: application/json` jest „niebezpieczne”, więc przeglądarka najpierw wysyła **preflight**, czyli `OPTIONS` z pytaniem, czy może. Polityka `FrontendPolicy` odpowiada, że origin `5173`, nagłówki `Authorization` i `Content-Type` oraz wymienione metody są dozwolone.

CORS chroni użytkownika przeglądarki, a nie serwer. `curl` go ignoruje.

### Swagger / OpenAPI

OpenAPI to opis API w JSON-ie (endpointy, typy, kody). Swagger UI to strona, która z niego generuje formularze do testowania. Definicja bezpieczeństwa `BearerAuth` dodaje przycisk Authorize: wklejasz token, a Swagger dokleja nagłówek do każdego żądania.

### Globalna obsługa wyjątków

Zamiast `try/catch` w każdym kontrolerze jest jeden `IExceptionHandler` (`ApiExceptionHandler`), który tłumaczy typ wyjątku na kod HTTP:

| Wyjątek | Kod |
|---|---|
| `DomainValidationException`, `RequestValidationException` | 400 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |
| `ExternalServiceUnavailableException` | 503 |
| każdy inny | 500 (z logiem, bez szczegółów dla klienta) |

### Cache i cache stampede

**Cache** to kopia danych trzymana bliżej, żeby nie pytać źródła za każdym razem. **TTL** (time to live) mówi, jak długo kopia jest ważna. Projekt ma dwa poziomy:

1. `IMemoryCache` (RAM), czyli najszybszy dostęp,
2. plik `cache/stops.json` dla przystanków, który przetrwa restart serwera i działa jako ratunek, gdy ZTM leży.

**Cache stampede** to sytuacja, w której wpis wygasa, a 50 użytkowników naraz pyta o dane. Bez ochrony do ZTM idzie wtedy 50 identycznych żądań. Projekt używa `SemaphoreSlim` na klucz i wzorca *double-checked*: po wejściu do sekcji krytycznej jeszcze raz sprawdza cache, bo ktoś mógł go już wypełnić.

### Bounding Box

Prostokąt na mapie opisany czterema liczbami `minLat`, `maxLat`, `minLon`, `maxLon`. Punkt jest w środku, gdy `minLat ≤ lat ≤ maxLat ∧ minLon ≤ lon ≤ maxLon`. W projekcie to obiekt wartości `BoundingBox` z metodą `Contains`, a niepoprawny prostokąt (min > max) daje 400.

## II.2 Frontend – React 19

### Komponent, JSX, Virtual DOM

Komponent to funkcja, która dostaje **props** i zwraca opis interfejsu w JSX. JSX kompiluje się do wywołań `createElement`, a React buduje z nich **wirtualne drzewo**. Po zmianie stanu React liczy nowe drzewo, porównuje je ze starym (*reconciliation*, silnik Fiber) i zmienia w prawdziwym DOM tylko różnice.

### Props Down, Callbacks Up i Lifting State Up

Dane płyną **w dół** propsami, a zdarzenia płyną **w górę** wywołaniami funkcji podanych w propsach. Gdy dwóch braci potrzebuje tego samego stanu, stan **podnosi się** do wspólnego rodzica (*lifting state up*). W projekcie `WatchpointBoard` trzyma `editingId` i `busyId`, a `WatchpointCard` i `WatchpointEditForm` tylko je dostają i zgłaszają zdarzenia (`onEdit`, `onDelete`, `onSubmit`, `onCancel`).

### Projekcja treści (`children`)

Komponent nie musi wiedzieć, co ma w środku. Rodzic wstawia treść między znaczniki, a komponent renderuje ją w swoim miejscu: `{children}`. `WatchpointCard` raz pokazuje tabelę odjazdów, a raz formularz edycji, i o tym, co wyświetli, decyduje `WatchpointBoard`. `Panel` ma dodatkowo „sloty nazwane” jako propsy typu `ReactNode` (`title`, `actions`, `footer`). To odpowiednik `<slot name>` z Vue.

### Hooki

| Hook | Do czego | Przykład w projekcie |
|---|---|---|
| `useState` | lokalny stan, a zmiana powoduje render | `editingId` w `WatchpointBoard` |
| `useRef` | wartość, która przetrwa render i **nie** powoduje renderu, albo uchwyt do węzła DOM | timer debounce w `useMapViewport`, `<div>` dla Vue w `VueRadarHost` |
| `useEffect` | kod **po** renderze (efekty uboczne: timery, subskrypcje, montowanie obcej biblioteki) z funkcją sprzątającą | czyszczenie timera, montowanie mikrofrontendu |
| `useMemo` | zapamiętanie wyniku obliczenia, dopóki nie zmienią się zależności | `watchedStopIds` jako `Set` w `RadarPage` |
| `useCallback` | zapamiętanie funkcji (stabilna referencja) | `updateViewport`, `useDelayHighlightRef` |

**Zasady hooków:** wywołuje się je tylko na najwyższym poziomie komponentu albo innego hooka, nigdy w `if` ani w pętli, bo React rozpoznaje je po kolejności.

**StrictMode** w trybie dev celowo montuje, odmontowuje i montuje komponenty jeszcze raz. Efekty wykonują się wtedy dwa razy, co wykrywa brak sprzątania. Dlatego każdy efekt w projekcie ma cleanup.

### Własny hook (custom hook)

Funkcja `use…`, która łączy inne hooki w logikę wielokrotnego użytku. `useMapViewport` łączy `useState` (BBox, zoom), `useRef` (timer), `useCallback` (stabilna `updateViewport`) i `useEffect` (cleanup). Na zewnątrz zwraca proste API: `viewport`, `isZoomCutOff`, `isQueryEnabled`, `updateViewport`. Komponent mapy nie wie nic o debouncingu.

### Debouncing

Odłożenie reakcji do chwili, gdy zdarzenia przestaną przychodzić. Podczas przeciągania mapy `moveend` może przyjść wiele razy, ale zapytanie idzie dopiero 300 ms po ostatnim. Każde nowe zdarzenie kasuje poprzedni timer (`clearTimeout`) i ustawia nowy.

### Callback Ref z funkcją czyszczącą (nowość React 19)

`ref` może być funkcją, którą React wywołuje z węzłem DOM po jego wstawieniu. **Od React 19 ta funkcja może zwrócić cleanup**, który React wywoła, gdy węzeł zniknie albo zmieni się sama funkcja ref, np. gdy zmienią się zależności `useCallback`.

```ts
return useCallback((node: T | null) => {
  if (!node || !isDelayAlert(delaySeconds, thresholdSeconds)) return;
  node.classList.add(...DELAY_ALERT_CLASSES);
  node.dataset.delayAlert = 'true';
  return () => {
    node.classList.remove(...DELAY_ALERT_CLASSES);
    delete node.dataset.delayAlert;
  };
}, [delaySeconds, thresholdSeconds]);
```

Wiersz tabeli dostaje czerwone wyróżnienie, gdy opóźnienie przekracza próg. Po zmianie progu stara funkcja ref sprząta, a nowa decyduje od nowa.

### Routing SPA (React Router v7)

SPA ma jedną stronę HTML, a zmiana adresu nie przeładowuje strony. Router podmienia komponent zależnie od ścieżki i używa History API. `<Route element={<AppLayout/>}>` z `<Outlet/>` to wspólny układ z nawigacją. `RequireAuth` to „strażnik”, który przekierowuje niezalogowanego na `/login` i zapamiętuje, skąd przyszedł.

### Stan klienta a stan serwera

To kluczowe rozróżnienie w zadaniu (7 pkt):

| | stan klienta | stan serwera |
|---|---|---|
| przykład | token, wybrany przystanek, śledzony pojazd | lista punktów, odjazdy, przystanki w widoku |
| właściciel | przeglądarka | backend, a my mamy tylko kopię |
| problemy | synchronizacja między komponentami | nieaktualność, ładowanie, błędy, ponawianie, cache |
| narzędzie | **Zustand** | **TanStack Query** |

### Zustand

Mały globalny store bez Providera. `create()` zwraca hook, a komponent subskrybuje **wycinek** stanu selektorem: `useAuthStore(s => s.token)`. Rerender następuje tylko wtedy, gdy zmieni się ten wycinek, co jest przewagą nad Context API, gdzie rerenderują się wszyscy konsumenci. Middleware **`persist`** zapisuje stan w `localStorage` (klucz `transit-radar-auth`), więc po odświeżeniu strony użytkownik jest dalej zalogowany. Poza komponentami stan czyta się przez `useAuthStore.getState()`, i tak robi `apiFetch`.

### Centralny klient HTTP (`apiFetch`)

Jedna funkcja dla wszystkich żądań:

- dokleja `Authorization: Bearer` z Zustand,
- ustawia `Content-Type`,
- zamienia błędy na `ApiError` z kodem,
- **przy 401 wylogowuje**, bo token wygasł albo jest zły, więc nie ma sensu go trzymać,
- obsługuje 204 No Content.

Dzięki temu żaden komponent nie zajmuje się nagłówkami.

### TanStack Query

Biblioteka do stanu serwera. Pojęcia:

| Pojęcie | Znaczenie | W projekcie |
|---|---|---|
| `queryKey` | identyfikator danych w cache. Inny klucz to inne dane | `['ztm','viewport',minLat,…]`, `['watchpoints', userId]` |
| `queryFn` | funkcja pobierająca, dostaje `signal` do anulowania | `transitApi.getWatchpoints(signal)` |
| `enabled` | czy zapytanie w ogóle może się wykonać | `isQueryEnabled`, czyli zoom ≥ 14 → **Zoom Cutoff** |
| `staleTime` | jak długo dane uchodzą za świeże i nie są pobierane ponownie | 15 s globalnie |
| `refetchInterval` | automatyczne odświeżanie co N ms | pojazdy 15 s, śledzony pojazd 10 s, punkty 20 s |
| `placeholderData: keepPreviousData` | przy zmianie klucza pokazuj stare dane, dopóki nie przyjdą nowe | brak migotania przy przesuwaniu mapy |
| `useMutation` | operacja zmieniająca dane (POST/PUT/DELETE) | `createMutation`, `updateMutation`, `deleteMutation` |
| `invalidateQueries` | oznacza dane jako nieaktualne i wymusza ponowne pobranie | po każdej mutacji `['watchpoints']` |
| `retry` | ponawianie błędów | w `main.tsx` nie ponawia przy 400/401/403/404, bo to nie są błędy przejściowe |

### TanStack Table

Biblioteka „headless”: liczy wiersze, sortowanie i filtry, ale nie renderuje HTML-a, bo ten pisze się samemu z Tailwindem. `useReactTable` z `getSortedRowModel` (klik w nagłówek), `getFilteredRowModel` + `globalFilterFn` (pole tekstowe) i `sortDescFirst` dla opóźnienia, żeby największe były na górze.

### Tailwind CSS v4

Klasy narzędziowe (`grid`, `lg:grid-cols-[…]`, `bg-red-50`) zamiast własnych plików CSS. W wersji 4 konfiguracja jest w CSS (`@import "tailwindcss"`, `@theme`), a integracja z Vite przez `@tailwindcss/vite`. Prefiks `lg:` to breakpoint: na dużym ekranie jest Split-View (mapa | panel), a na telefonie układ pionowy.

### Vite

Bundler i serwer dev: w trybie dev serwuje moduły ES bez pakowania, a w produkcji buduje zoptymalizowane pliki. Zmienne `import.meta.env.VITE_*` są **wstawiane w czasie budowania**. Dlatego w Dockerze adres API idzie jako `ARG`, a nie zmienna runtime.

## II.3 Mapa – Leaflet i OpenStreetMap

- **OSM** to darmowe kafelki mapy (`tile.openstreetmap.org/{z}/{x}/{y}.png`).
- **Leaflet** to biblioteka JS mapy, a **react-leaflet** to jej komponenty dla Reacta (`MapContainer`, `CircleMarker`, `Popup`, `useMapEvents`).
- **Zoom**: na poziomie 10 widać całe Trójmiasto, a na 19 pojedyncze budynki. Każdy poziom w górę to dwa razy mniejszy obszar. Od zoomu 14 w widoku jest rozsądna liczba przystanków.
- **`getBounds()`** zwraca narożniki widoku (`getSouth/North/West/East`), czyli dokładnie BBox wysyłany do API. Projekt zaokrągla je do 4 miejsc (ok. 11 m), żeby drobne ruchy dawały ten sam `queryKey`.
- **`preferCanvas: true`** rysuje znaczniki na jednym `<canvas>` zamiast setek elementów DOM, więc działa szybciej.
- **`flyTo` / `panTo`**: animowane przejście do punktu. `flyTo` z animacją zoomu przy pierwszej pozycji pojazdu, `panTo` przy kolejnych.
- **`invalidateSize()`** każe Leafletowi przeliczyć rozmiar kontenera, gdy ten zmienił się po utworzeniu mapy.

## II.4 Vue 3.5 (potrzebne do mikrofrontendu)

| Pojęcie | Znaczenie | Odpowiednik w React |
|---|---|---|
| reaktywność (Proxy) | Vue śledzi, które dane czyta szablon, i sam odświeża to, co od nich zależy | rerender po `setState` |
| `ref` / `shallowRef` | reaktywna wartość, `shallowRef` reaguje tylko na podmianę całego obiektu | `useState` |
| `computed` | wartość pochodna, przeliczana leniwie | `useMemo` |
| `watch` | reakcja na zmianę wartości (efekt uboczny) | `useEffect` z zależnościami |
| SFC `<script setup lang="ts">` | komponent w jednym pliku `.vue`: logika, szablon, styl | plik `.tsx` |
| composable `use*` | funkcja z logiką reaktywną wielokrotnego użytku | custom hook |
| dyrektywa (`v-delay-badge`) | niskopoziomowy dostęp do elementu DOM z hookami `mounted`/`updated`/`beforeUnmount` | callback ref |
| wtyczka (`app.use(plugin)`) | globalna rejestracja dyrektyw i komponentów | – |
| **Pinia** | store (stan globalny), `defineStore` | Zustand |
| `@tanstack/vue-query` | TanStack Query dla Vue | `@tanstack/react-query` |

Przewaga Vue przy mapie: `watch` reaguje dokładnie na zmianę wskazanej wartości, więc łatwo jest powiedzieć „przerysuj przystanki tylko wtedy, gdy zmieniła się ich lista”.

## II.5 Testowanie

### Piramida testów

Na dole jest dużo szybkich testów jednostkowych, wyżej mniej integracyjnych, a na szczycie kilka wolnych E2E.

| Poziom | Narzędzie | Co testuje w projekcie |
|---|---|---|
| unit backend | xUnit | VO, handlery CQRS z fałszywymi repozytoriami, profil AutoMappera |
| integracja backend | xUnit + **`WebApplicationFactory<Program>`** | prawdziwy potok HTTP w pamięci: JWT, `[Authorize]`, EF na pliku SQLite, CRUD, Swagger. ZTM podmieniony na `FakeZtmDataProvider` |
| unit frontend | Vitest | hook `useMapViewport` (fałszywe timery `vi.useFakeTimers`), `apiFetch` |
| komponent | Vitest + **Testing Library** / Vue Test Utils | `WatchpointCard`, `DeparturesTable`, `VueRadarHost`, `mountRadarMap` |
| E2E | **Playwright** | prawdziwa przeglądarka, prawdziwy backend i remote |

- **`WebApplicationFactory`** uruchamia całe API w procesie testu bez sieci. `public partial class Program` w `Program.cs` jest po to, żeby test widział klasę `Program`.
- **Testing Library** testuje tak, jak patrzy użytkownik: szuka po roli i tekście (`getByRole('button', {name: 'Usuń'})`), a nie po klasach CSS. `userEvent` symuluje prawdziwe kliknięcia i pisanie.
- **Page Object Model** to klasa, która opakowuje stronę: ma lokatory i metody biznesowe (`registerAndLogin`, `addWatchpoint`, `zoomOut`), ale **nie ma asercji**. Asercje są w specyfikacji. Gdy zmieni się wygląd strony, poprawia się jedną klasę, a nie każdy test.

## II.6 Mikrofrontendy – w skrócie

Pełny opis jest w części VI. Najważniejsze:

- **Idea**: kilka niezależnie budowanych i wdrażanych aplikacji frontendowych, składanych w przeglądarce w czasie działania. Tutaj host w React (`:5173`) i remote w Vue (`:5001`).
- **Module Federation**: remote wystawia moduły w manifeście `remoteEntry.js`, a host pobiera je dynamicznie przez `import('transit_remote_vue/mountRadarMap')`.
- **Adapter montujący**: Vue nie wejdzie do JSX, więc remote wystawia funkcję `mountRadarMap(div, props) → { update, unmount }`, a React woła ją na swoim `<div>` w `useEffect`.
- **Most stanu**: propsy w dół (token, obserwowane przystanki, śledzony pojazd), callbacki w górę (`onStopSelect`, `onWatchStop`). Po stronie Vue wszystko trafia do Pinii.
- **Odporność**: gdy remote nie działa, host pokazuje mapę napisaną w React.

## II.7 Docker

- **Obraz** to szablon (system plików i polecenie startowe), a **kontener** to uruchomiony obraz.
- **Multi-stage build**: pierwszy etap z SDK/Node kompiluje, a drugi, lekki (`aspnet`, `nginx`), dostaje tylko wynik. Obraz końcowy nie zawiera kompilatora.
- **docker-compose** opisuje kilka kontenerów, porty, zmienne i wolumeny. Jedno `docker compose up` uruchamia całość.
- **Wolumen** to trwałe miejsce na dane poza kontenerem. Tu trzyma bazę SQLite i plik cache przystanków.
- **nginx** serwuje zbudowane pliki SPA. Dla hosta ma fallback na `index.html`, żeby `/radar` po odświeżeniu nie dawało 404, a dla remote nagłówki CORS i cache.

---

# CZĘŚĆ III. JAK TO DZIAŁA – PRZEPŁYWY KROK PO KROKU

## III.1 Rejestracja i logowanie

```
LoginPage (React)                      API                                   SQLite
   │ POST /api/auth/register {login,password}
   ├──────────────────────────────────► AuthController.Register
   │                                     └─ _mediator.Send(RegisterUserCommand)
   │                                         ├─ hasło < 6 znaków? → RequestValidationException → 400
   │                                         ├─ new UserName(login)  → zły login → 400
   │                                         ├─ repo.ExistsAsync → tak → ConflictException → 409
   │                                         ├─ hasher.HashPassword (PBKDF2 + sól)
   │                                         └─ repo.AddAsync ────────────────────► INSERT Users
   │ ◄──────────────── 201 AuthUserDto (bez hasha)
   │ POST /api/auth/login
   ├──────────────────────────────────► LoginUserCommand
   │                                     ├─ znajdź użytkownika, VerifyHashedPassword
   │                                     ├─ user.RegisterLogon() → LastLogonDate
   │                                     └─ JwtTokenGenerator: claims sub, unique_name, jti, iat + exp, iss, aud, HS256
   │ ◄──────────────── 200 {token, expiresAt, user}
   └─ authStore.setAuth(token, user) → persist → localStorage['transit-radar-auth']
```

## III.2 Wejście na `/radar` i ładowanie mapy

1. React Router renderuje `RadarPage` → `VueRadarHost`.
2. `VueRadarHost` pobiera `remoteEntry.js` z `:5001` i montuje mapę Vue w swoim `<div>`, przekazując `apiBaseUrl` i token. Gdy remote nie odpowiada, renderuje `RadarMap` w React. Dalsze kroki są w obu mapach takie same.
3. Leaflet tworzy mapę (Gdańsk, zoom 15) i emituje pierwszy widok.
4. `useMapViewport` czeka 300 ms (debounce) i ustawia BBox.
5. TanStack Query: klucz `['ztm','viewport',minLat,maxLat,minLon,maxLon]`, `enabled = zoom ≥ 14` → `GET /api/ztm/viewport?minLat=…`.
6. Backend: `ZtmController` → `GetMapViewportQuery`:
   - `new BoundingBox(...)`, a niepoprawny daje 400,
   - `GetStopsAsync()`: RAM → plik → ZTM, z TTL 24 h,
   - `GetVehiclesAsync()`: RAM, a co 15 s ZTM,
   - filtr `BoundingBox.Contains`, limit 1500 przystanków,
   - `MapViewportDto` przez AutoMapper.
7. Mapa rysuje przystanki (canvas) i pojazdy (ikony z numerem linii), a status pokazuje „N przystanków · M pojazdów”.
8. Co 15 s `refetchInterval` odświeża dane, więc pojazdy się przesuwają.

**Oddalenie poniżej 14:** flaga `isZoomCutOff` ustawia się natychmiast, bez debounce, `enabled` przechodzi na `false`, znaczniki znikają, pojawia się `role="alert"` z komunikatem, a status zmienia się na „Zapytania wstrzymane”. Żadne żądanie nie wychodzi, co sprawdza test E2E.

## III.3 Dodanie punktu przesiadkowego z mapy

1. Klik w przystanek otwiera popup z „Pokaż najbliższe odjazdy” i, dla zalogowanego, „Obserwuj”.
2. „Obserwuj” wywołuje `onWatchStop(stop)` (w mapie Vue przez callback do Reacta) → `createMutation.mutate({...})`.
3. `apiFetch` → `POST /api/watchpoints` z Bearer.
4. Backend:
   - `[Authorize]` sprawdza token,
   - `CreateWatchpointCommand(userId z tokena, ...)`,
   - współrzędne bierze **ze słownika ZTM**, a nie od klienta,
   - tworzy VO (`GeoCoordinates`, `DelayThreshold`),
   - duplikat daje 409, nieznany przystanek 404, sukces 201.
5. `onSuccess` → `invalidateQueries(['watchpoints'])` → TanStack pobiera listę od nowa.
6. Nowa lista → `watchedStopIds` → mapa rysuje ten przystanek na czerwono, a na liście pojawia się karta.

## III.4 Dashboard „Moje punkty” z odjazdami na żywo

`GET /api/watchpoints` → `GetUserWatchpointsWithLiveDelaysQuery`:

1. pobiera punkty użytkownika z bazy,
2. **równolegle** (`Task.WhenAll`) pobiera odjazdy dla każdego przystanku (cache 15 s na przystanek),
3. zostawia tylko obserwowane linie (`watchpoint.IsLineObserved`, pusta lista oznacza wszystkie linie),
4. dla każdego kursu ustawia `IsAlertExceeded = DelayThreshold.IsExceededBy(delayInSeconds)`,
5. liczy `AlertCount` i dokleja nazwę przystanku. Gdy ZTM nie odpowiada, karta i tak przychodzi z `isLiveDataAvailable = false`.

Na froncie `WatchpointBoard` renderuje `WatchpointCard` z `DeparturesTable` jako `children`. W tabeli `DepartureRow` używa `useDelayHighlightRef`, więc wiersze ponad progiem są czerwone. Lista odświeża się co 20 s.

## III.5 Śledzenie pojazdu (bonus)

1. Klik w wiersz tabeli odjazdów → `radarStore.trackVehicle({vehicleId, ...})`. Na `/my-watchpoints` aplikacja dodatkowo przechodzi na `/radar`.
2. `focusedVehicleId` trafia do mapy (do Vue przez `update()`).
3. Zapytanie `GET /api/ztm/vehicles/{id}` co 10 s (backend bierze dane z 15-sekundowego cache GPS).
4. Pierwsza pozycja: `flyTo` z zoomem co najmniej 16. Kolejne: `panTo`. Pulsujący znacznik ze strzałką obróconą o `direction`, przerywany wektor kierunku jazdy, etykieta z prędkością, kierunkiem kompasu i opóźnieniem.

## III.6 Wygaśnięcie tokena

Token żyje 120 minut. Gdy wygaśnie, następne żądanie z Bearer dostaje 401, `apiFetch` wywołuje `logout()`, Zustand czyści stan i `localStorage`, a `RequireAuth` na chronionej stronie przekierowuje na `/login`.

---

# CZĘŚĆ IV. JAK TO ZROBIĆ OD ZERA – KOLEJNOŚĆ PRACY

Kolejność, w jakiej warto budować taki projekt, żeby po każdym kroku coś działało i dało się to sprawdzić:

1. **Solucja .NET** wg skryptu z zadania: `dotnet new sln --format sln`, 4 × `classlib`/`webapi --use-controllers` + `xunit` z `-f net8.0`, `dotnet sln add`, referencje między warstwami, pakiety NuGet.
2. **Domain**: obiekty wartości z walidacją, encje z zachowaniami, interfejsy repozytoriów, `DomainValidationException`. Od razu testy VO, bo nie potrzebują niczego innego.
3. **Application**: DTO, profil AutoMappera, abstrakcje (`IPasswordHasherService`, `IJwtTokenGenerator`, `IZtmDataProvider`), komendy i zapytania z handlerami, `AddApplication()`. Testy handlerów z fałszywymi repozytoriami.
4. **Infrastructure**:
   - `AppDbContext` z konfiguracjami i repozytoriami, potem `dotnet ef migrations add InitialCreate`,
   - haszowanie i JWT,
   - klient ZTM z cache,
   - `AddInfrastructure()`.
5. **Api**: `Program.cs` (DI, JWT, CORS, Swagger, obsługa wyjątków, migracja przy starcie), cienkie kontrolery, `dotnet user-secrets set "JwtAuthentication:Key" ...`. Testy integracyjne na `WebApplicationFactory`. Ręczna próba w Swaggerze.
6. **Frontend – szkielet**: `npm create vite@latest transit-radar-web -- --template react-ts`, Tailwind, React Router, `QueryClientProvider`, `AppLayout`, strony.
7. **Logowanie**: `authStore` z `persist`, `apiFetch`, `LoginPage`, `RequireAuth`.
8. **Punkty przesiadkowe**: `useZtmWatchpoints` (query + 3 mutacje), multikomponent `WatchpointBoard` / `WatchpointCard` / `WatchpointEditForm`, `DeparturesTable` (TanStack Table), `useDelayHighlightRef`. Testy komponentów.
9. **Mapa**: `RadarMap` z react-leaflet, `MapViewportListener`, `useMapViewport` z debounce i cutoffem, `useZtmViewport`, popupy, Split-View. Test hooka.
10. **Śledzenie pojazdu**: `radarStore.trackVehicle`, `useTrackedVehicle`, `TrackedVehicleLayer`, `TrackedVehiclePanel`.
11. **E2E**: `playwright.config.ts` z `webServer`, POM `RadarPage`, scenariusze.
12. **Mikrofrontend**: projekt `transit-remote-vue`, adapter `mountRadarMap`, Pinia jako most, Module Federation po obu stronach, `VueRadarHost` z fallbackiem, testy remote, E2E dla MFE. Szczegółowe kroki są w części VI, §10.
13. **Docker**: trzy Dockerfile (multi-stage), dwa `nginx.conf`, `docker-compose.yml`, `.env` z `JWT_KEY`.

---

# CZĘŚĆ V. REALIZACJA – JAK ZOSTAŁO ZROBIONE KAŻDE WYMAGANIE

Szczegółowy opis implementacji: struktura repozytorium, uruchamianie, każda część zadania z plikami, testy, bonusy, rozbieżności z API ZTM, kontrakt REST i mapa wymagań. Oznaczenia „§N” w tej części odnoszą się do rozdziałów V.N.

## V.1 Struktura repozytorium

```
proj3/TransitRadar/
├── TransitRadar.sln                    solucja .NET (otwierasz ją w Riderze)
├── TransitRadar.Domain/                warstwa domeny – zero pakietów NuGet
│   ├── Entities/                       User, Watchpoint
│   ├── ValueObjects/                   UserName, GeoCoordinates, DelayThreshold, BoundingBox
│   ├── Interfaces/                     IUserRepository, IWatchpointRepository
│   └── Exceptions/                     DomainValidationException
├── TransitRadar.Application/           warstwa aplikacji – CQRS (MediatR), DTO, AutoMapper
│   ├── Abstractions/                   IPasswordHasherService, IJwtTokenGenerator, IZtmDataProvider
│   ├── Auth/Commands/                  RegisterUserCommand, LoginUserCommand
│   ├── Watchpoints/Commands/           Create/Update/DeleteWatchpointCommand
│   ├── Watchpoints/Queries/            GetUserWatchpointsWithLiveDelaysQuery
│   ├── Ztm/Queries/                    GetMapViewportQuery, GetStopDeparturesQuery, GetVehiclePositionQuery
│   ├── Ztm/ZtmModels.cs                modele odczytu danych ZTM
│   ├── DTOs/                           kontrakty HTTP
│   ├── Mappings/                       profil AutoMappera
│   └── Exceptions/                     wyjątki aplikacyjne (409/404/400/503)
├── TransitRadar.Infrastructure/        EF Core + SQLite, bezpieczeństwo, klient ZTM z cache
│   ├── Persistence/                    AppDbContext, konfiguracje encji, repozytoria, Migrations/
│   ├── Security/                       PasswordHasherService (IPasswordHasher<User>), JwtTokenGenerator
│   └── Ztm/                            CachedZtmDataProvider, ZtmJsonParser, ZtmOptions
├── TransitRadar.Api/                   cienkie kontrolery, Program.cs, obsługa wyjątków, Dockerfile
├── TransitRadar.Tests/                 xUnit: ValueObjectsAndCqrsTests + AuthAndWatchpointsApiTests
├── transit-radar-web/                  frontend React 19 + Vite + TS
│   ├── src/api/                        apiFetch (Bearer + auto-logout 401), transitApi
│   ├── src/stores/                     Zustand: authStore (persist→localStorage), radarStore
│   ├── src/hooks/                      useMapViewport, useZtmQueries, useZtmWatchpoints, useDelayHighlightRef
│   ├── src/components/                 layout/, ui/, map/, watchpoints/, departures/
│   ├── src/pages/                      LoginPage, RadarPage, MyWatchpointsPage, NotFoundPage
│   ├── e2e/                            Playwright: pages/RadarPage.ts (POM) + radar.spec.ts
│   ├── src/mfe/                        most do mikrofrontendu: VueRadarHost, loadRadarRemote, typy
│   ├── Dockerfile, nginx.conf          obraz produkcyjny SPA
│   └── playwright.config.ts, vite.config.ts (host Module Federation)
├── transit-remote-vue/                 mikrofrontend Vue 3.5 + Pinia + Leaflet (remote, port 5001)
│   ├── src/mountRadarMap.ts            adapter mount/update/unmount wystawiany jako ./mountRadarMap
│   ├── src/components/RadarMapWidget.vue  mapa OSM: BBox, odcięcie zoomu, śledzenie pojazdu
│   ├── src/stores/bridgeStore.ts       Pinia – stan otrzymany od hosta + callbacki do hosta
│   ├── src/composables/                useMapViewport, useZtmQueries (@tanstack/vue-query)
│   ├── src/directives/vDelayBadge.ts   dyrektywa v-delay-badge + wtyczka rejestrująca
│   ├── Dockerfile, nginx.conf          obraz remote (nagłówki CORS dla remoteEntry.js)
│   └── vite.config.ts                  remote Module Federation (filename: remoteEntry.js)
├── docker-compose.yml                  api + remote + web jednym poleceniem
├── .env.example                        szablon zmiennej JWT_KEY dla Dockera (.env jest w .gitignore)
├── DOKUMENTACJA.md                     opis realizacji (ta część V)
├── MIKROFRONTENDY.md                   notatka o MFE (część VI)
└── KOMPENDIUM.md                       ten plik
```

---

## V.2 Jak uruchomić projekt

### Wymagania (macOS)

- .NET SDK 8 (u Ciebie są zainstalowane SDK 8.0.420 i 10.0.x – projekty celują w `net8.0`)
- Node.js ≥ 20 (u Ciebie v25 przez nvm)
- certyfikat deweloperski HTTPS – **już zaufany** na Twoim Macu (`dotnet dev-certs https --check --trust` → OK)
- opcjonalnie Docker Desktop

### Backend (Rider)

1. `File → Open` → `proj3/TransitRadar/TransitRadar.sln`.
2. Konfiguracja uruchomieniowa **TransitRadar.Api: https** (z `launchSettings.json`) → ▶.
3. Otworzy się Swagger: `https://localhost:7081/swagger` (HTTP: `http://localhost:5081`).

Klucz JWT jest już zapisany w **User Secrets** (poza repozytorium). Gdy uruchamiasz projekt na innym komputerze, ustaw go ponownie:

```bash
cd TransitRadar.Api
dotnet user-secrets set "JwtAuthentication:Key" "$(openssl rand -base64 48)"
```

W Riderze: PPM na projekcie `TransitRadar.Api` → *Tools → .NET User Secrets*.

Z terminala:

```bash
dotnet run --project TransitRadar.Api --launch-profile https
```

Baza `transitradar.db` (SQLite) tworzy się sama przy starcie (`Database.Migrate()`), a słownik przystanków trafia do `TransitRadar.Api/cache/stops.json`.

### Frontend (host React + remote Vue)

Najpierw mikrofrontend mapy. Zgodnie z sekcją 7 zadania remote jest budowany i serwowany przez `vite preview` na porcie 5001:

```bash
cd transit-remote-vue
npm install
npm run serve:remote
```

Potem w drugim terminalu host:

```bash
cd transit-radar-web
npm install
npm run dev
```

Aplikacja działa pod `http://localhost:5173` i łączy się z `https://localhost:7081` (`.env` → `VITE_API_URL`). Mapę na `/radar` host pobiera w trakcie działania z `http://localhost:5001/remoteEntry.js` (`VITE_RADAR_REMOTE_ENTRY`).

Jeśli remote nie działa, host automatycznie pokazuje własną mapę React. Ten sam efekt da się wymusić zmienną `VITE_RADAR_REMOTE=off`.

Remote można też otworzyć samodzielnie pod `http://localhost:5001` – strona `index.html` montuje mapę tym samym adapterem i pokazuje zdarzenia wysyłane do hosta.

### Testy

```bash
dotnet test
```

```bash
cd transit-radar-web && npm test
```

```bash
cd transit-remote-vue && npm test
```

```bash
cd transit-radar-web && npx playwright install chromium && npm run test:e2e
```

Testy E2E same uruchamiają remote Vue (port 5001), backend (port 5181, osobna baza `transitradar-e2e.db`) i host (port 5174), więc nie kolidują z serwerami deweloperskimi. Wymagają internetu, bo backend korzysta z prawdziwego API ZTM.

W Riderze testy xUnit uruchomisz z okna **Unit Tests**, a Vitest i Playwright z ikon ▶ przy plikach `*.spec.ts(x)` (Rider ma wbudowaną obsługę obu narzędzi).

### Docker

```bash
cp .env.example .env
```

Wpisz w `.env` własny `JWT_KEY` (lokalnie plik `.env` z losowym kluczem już istnieje), a potem:

```bash
docker compose up --build
```

Frontend będzie pod `http://localhost:5173`, mikrofrontend mapy pod `http://localhost:5001/remoteEntry.js`, a API pod `http://localhost:5081/swagger`.

---

## V.3 Krok 0 – inicjalizacja środowiska

**Wymaganie:** wykonać skrypt inicjalizacyjny wariantu A (solucja .NET z 5 projektami, referencje Clean Architecture, pakiety NuGet, projekt Vite).

**Co zrobiłem:** wykonałem skrypt krok po kroku (`dotnet new sln/classlib/webapi --use-controllers/xunit`, `dotnet sln add`, `dotnet add reference`, `dotnet add package`). Referencje projektów są dokładnie takie jak w skrypcie:

```
Application → Domain
Infrastructure → Domain, Application
Api → Application, Infrastructure
Tests → Domain, Application, Api
```

Dzięki temu kompilator pilnuje kierunku zależności, a Domain nie widzi niczego poza sobą.

### Odstępstwa wymuszone przez aktualne wersje narzędzi

| Problem | Przyczyna | Rozwiązanie |
|---|---|---|
| `dotnet new sln` utworzył `TransitRadar.slnx` | SDK 10 domyślnie tworzy nowy format XML | `dotnet new sln --format sln` – klasyczny `.sln`, zgodny z każdą wersją Ridera |
| Projekty miałyby `net10.0` | domyślny TFM SDK 10 | `-f net8.0` – zgodnie z wymaganiem „.NET 8/9+” i z narzędziem `dotnet-ef 8` |
| `--template react-swc-ts` utworzył projekt **vanilla** | `create-vite` 9.x usunął szablon `react-swc-ts` i po cichu użył domyślnego | `--template react-ts`, potem ręczna podmiana `@vitejs/plugin-react` na `@vitejs/plugin-react-swc` (SWC jak w instrukcji) |
| `npm install react-router` pobrał **v8** | najnowsza wersja | przypięte `react-router@7` – zadanie wymaga React Router v7 |
| `@tanstack/react-table` pobrał **v9** | nowe API | przypięte `@tanstack/react-table@8` – API `useReactTable` z instrukcji React |
| AutoMapper 13 – 3 podatności *high* (GHSA-rvv3…, GHSA-6vhm…, GHSA-gpwp…) | rekurencja → DoS | aktualizacja do **15.1.4** (pierwsza wersja łatająca wszystkie). Od v15 AutoMapper przyjmuje opcjonalny klucz licencyjny (`AutoMapper:LicenseKey` w konfiguracji), a bez niego tylko loguje ostrzeżenie |
| Token JWT bez `unique_name`, `exp`, `aud` (wykrył to test!) | AutoMapper 15 wciąga `Microsoft.IdentityModel.*` 8.14, a `System.IdentityModel.Tokens.Jwt` był w 7.1.2 – mieszane wersje psują serializację payloadu | wyrównanie całej rodziny IdentityModel do **8.14.0** (`System.IdentityModel.Tokens.Jwt` w Infrastructure, `Microsoft.IdentityModel.Protocols.OpenIdConnect` w Api) |

Uwaga: Vite przy testach wypisuje, że `plugin-react-swc` jest zbędny, bo żadne wtyczki SWC nie są używane. Wtyczkę zostawiłem celowo, bo wymaga jej skrypt zadania.

Pakiety NuGet (wersje przypięte):

| Projekt | Pakiety |
|---|---|
| Application | MediatR 12.4.1, AutoMapper 15.1.4 |
| Infrastructure | Microsoft.EntityFrameworkCore.Sqlite 8.0.11, Microsoft.Extensions.Identity.Core 8.0.11, System.IdentityModel.Tokens.Jwt 8.14.0, Microsoft.Extensions.Caching.Memory, Microsoft.Extensions.Http |
| Api | Microsoft.AspNetCore.Authentication.JwtBearer 8.0.11, Swashbuckle.AspNetCore 6.6.2, Microsoft.EntityFrameworkCore.Design 8.0.11 |
| Tests | Microsoft.AspNetCore.Mvc.Testing 8.0.11, xUnit |

Frontend: React 19.3, Vite 8, TypeScript 7, `@tanstack/react-query` 5, `@tanstack/react-table` 8, `zustand` 5, `leaflet` 1.9 + `react-leaflet` 5, `tailwindcss` 4 + `@tailwindcss/vite`, `react-router` 7, testy: `vitest` 5, `@testing-library/*`, `jsdom`, `@playwright/test`.

---

## V.4 Część 1 – Bezpieczeństwo, JWT, CORS, Swagger (15 pkt)

### [4 pkt] Rejestracja z haszowaniem haseł – `POST /api/auth/register`

**Wymaganie:** hasło nigdy jawnym tekstem (sól + skrót, w .NET `IPasswordHasher<User>`). Istniejący login → 409, za krótkie hasło → 400.

**Realizacja:**

- `TransitRadar.Infrastructure/Security/AuthServices.cs` → `PasswordHasherService` opakowuje **`IPasswordHasher<User>`** (`PasswordHasher<User>` z `Microsoft.Extensions.Identity.Core`, czyli PBKDF2 z losową solą i 100 000 iteracji). W bazie ląduje wyłącznie wynik `HashPassword`.
- `TransitRadar.Application/Auth/Commands/RegisterUserCommand.cs`:
  - hasło krótsze niż 6 znaków → `RequestValidationException` → **400**,
  - login niezgodny z regułami VO `UserName` (3–50 znaków, bez spacji) → `DomainValidationException` → **400**,
  - login już istnieje (porównanie po znormalizowanym VO) → `ConflictException` → **409**.
- Mapowanie wyjątków na kody HTTP robi jeden globalny handler `TransitRadar.Api/ExceptionHandling/ApiExceptionHandler.cs` (`IExceptionHandler` z .NET 8), dzięki czemu kontroler nie ma bloków `try/catch`. Wszystkie błędy mają jednolity format JSON `{"error": "...", "status": 409}`.
- Sukces → **201 Created** z `AuthUserDto` (bez hasła).

### [4 pkt] Logowanie i token JWT – `POST /api/auth/login`

**Wymaganie:** token JWS podpisany **HS256**, klucz z **User Secrets**, claimy `sub`, `unique_name`, `exp`.

**Realizacja:**

- `TransitRadar.Infrastructure/Security/AuthServices.cs` → `JwtTokenGenerator`: `SymmetricSecurityKey` + `SigningCredentials(…, HmacSha256)` + `JwtSecurityToken` + `JwtSecurityTokenHandler.WriteToken`.
- Claimy: `sub` (Guid użytkownika), `unique_name` (login), `jti`, `iat`, a `exp`, `nbf`, `iss`, `aud` uzupełnia `JwtSecurityToken`. Zweryfikowałem to dekodując prawdziwy token: nagłówek `{"alg":"HS256","typ":"JWT"}`.
- Klucz: `JwtAuthentication:Key` w **User Secrets** (`dotnet user-secrets init/set`, sekcja `UserSecretsId` w `TransitRadar.Api.csproj`). Klucz to 64 losowe bajty base64 (`openssl rand`) i nie występuje w żadnym pliku repozytorium. `Issuer`, `Audience` i czas ważności (120 min) leżą w `appsettings.json`, bo nie są tajne.
- Walidacja klucza przy starcie: `AddOptions<JwtSettings>().Validate(...)` w `TransitRadar.Infrastructure/DependencyInjection.cs` wymaga co najmniej 32 bajtów, a `Program.cs` przy braku klucza zatrzymuje start z czytelną instrukcją.
- `LoginUserCommand` aktualizuje `LastLogonDate` (`User.RegisterLogon()`). Złe hasło lub login → **401**. Komunikat jest celowo identyczny w obu przypadkach, żeby nie zdradzać, czy login istnieje.

### [4 pkt] Middleware JWT i CORS

**Realizacja (`TransitRadar.Api/Program.cs`):**

- `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` z `TokenValidationParameters`: `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, `ValidAlgorithms = [HS256]`, `ClockSkew = 30 s`. `MapInboundClaims = false`, więc claim `sub` nie jest przemianowany na długi URI Microsoftu, a `ClaimsPrincipalExtensions.GetUserId()` czyta go bezpośrednio.
- `WatchpointsController` ma atrybut **`[Authorize]`**, a `AuthController` i `ZtmController` – `[AllowAnonymous]` (mapa ZTM jest publiczna).
- CORS: polityka `FrontendPolicy` dla `http://localhost:5173` (lista w `appsettings.json` → `Cors:AllowedOrigins`) z nagłówkami `Authorization` i `Content-Type` oraz metodami GET/POST/PUT/DELETE/OPTIONS. Preflight sprawdziłem `curl -X OPTIONS`: zwraca `access-control-allow-origin: http://localhost:5173` i `access-control-allow-headers: Authorization,Content-Type`.
- Kolejność potoku jest zgodna z instrukcją: `UseExceptionHandler → UseHttpsRedirection → UseCors → UseAuthentication → UseAuthorization → MapControllers`.

### [3 pkt] Swagger UI z Authorize

- `/swagger` działa zawsze, nie tylko w Development, żeby był dostępny też w Dockerze.
- Definicja bezpieczeństwa nazywa się dokładnie **`BearerAuth`** (`SecuritySchemeType.Http`, `scheme: bearer`, `bearerFormat: JWT`) i obowiązuje globalnie. Przycisk **Authorize** przyjmuje sam token. Sprawdza to test `Swagger_ExposesBearerAuthSecurityScheme`.

---

## V.5 Część 2 – Clean Architecture, Value Objects, CQRS, DTO, ORM (20 pkt)

### [5 pkt] Warstwy i Value Objects

**Warstwy:** cztery projekty plus testy, a granice wymusza kompilator przez referencje. `TransitRadar.Domain.csproj` **nie ma ani jednego pakietu NuGet**, więc nie zna EF, ASP.NET ani JWT.

**Encje (`TransitRadar.Domain/Entities`):**

- `User`: `Id` (Guid), `UserName` (VO), `PasswordHash`, `LastLogonDate`, kolekcja `Watchpoints` (tylko do odczytu, z prywatnym polem `_watchpoints`, które EF zapełnia przez backing field). Ma prywatny konstruktor bezparametrowy dla EF.
- `Watchpoint`: `Id`, `UserId`, `StopId`, `CustomLabel`, `Coordinates` (VO `GeoCoordinates`), `DelayThreshold` (VO), `FilteredLines`, `CreatedAt`. Zachowania domenowe to `Rename`, `ChangeDelayThreshold`, `ChangeFilteredLines`, `BelongsTo(userId)` oraz `IsLineObserved(line)` (pusta lista oznacza wszystkie linie). Linie są normalizowane (trim, wielkie litery, bez duplikatów), a etykieta ma 1–100 znaków.

**Value Objects (`TransitRadar.Domain/ValueObjects`)** to `sealed record`, czyli porównanie strukturalne. Niezmienniki są sprawdzane w konstruktorze i łamią je `DomainValidationException` (→ 400):

| VO | Niezmienniki | Uwagi |
|---|---|---|
| `UserName` | 3–50 znaków po `Trim()`, bez białych znaków w środku, `ToLowerInvariant()` | `"  Student_ETI "` == `"student_eti"` |
| `GeoCoordinates` | `Lat ∈ [54.10, 54.80]`, `Lon ∈ [18.20, 19.00]` (granice włącznie), odrzuca `NaN` | Warszawa → wyjątek |
| `DelayThreshold` | `0 … 3600 s`, metoda domenowa **`IsExceededBy(int actualDelaySeconds)`** → `actual > Seconds` | opóźnienie równe progowi nie wyzwala alertu |
| `BoundingBox` (dodatkowy) | `min ≤ max`, zakresy geograficzne, metoda `Contains(lat, lon)` z nierównościami nieostrymi | wzór filtrowania z zadania przeniesiony do domeny |

Interpretacja zapisu „usuwa białe znaki” w `UserName`: usuwam spacje z brzegów, a login ze spacją w środku odrzucam, bo ciche sklejenie „jan kowalski” w „jankowalski” byłoby mylące.

### [5 pkt] CQRS + Mediator

Komendy, czyli zapis (`TransitRadar.Application/*/Commands`):

- `RegisterUserCommand`
- `LoginUserCommand`
- `CreateWatchpointCommand`
- `UpdateWatchpointCommand`
- `DeleteWatchpointCommand`

Zapytania, czyli odczyt bez efektów ubocznych (`*/Queries`):

- `GetMapViewportQuery`
- `GetUserWatchpointsWithLiveDelaysQuery`
- `GetStopDeparturesQuery`
- `GetVehiclePositionQuery`

Każdy `record …Command/Query : IRequest<T>` ma handler `IRequestHandler<,>` w tym samym pliku. Rejestracja: `services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(...))` w `TransitRadar.Application/DependencyInjection.cs`.

**Cienkie kontrolery** (`TransitRadar.Api/Controllers`) wstrzykują tylko `ISender` i każda akcja to jedna linijka `_mediator.Send(...)`, bez logiki i bez `try/catch`. `UserId` jest pobierany z tokena (`User.GetUserId()`) i przekazywany do komendy, więc klient nie może go podać sam.

### [5 pkt] DTO + AutoMapping

- `TransitRadar.Application/DTOs`: `AuthRequestDto`, `AuthUserDto`, `LoginResponseDto`, `StopDto`, `VehicleDto`, `MapViewportDto`, `DepartureDto`, `WatchpointDto`, `WatchpointWithDeparturesDto`, `CreateWatchpointRequestDto`, `UpdateWatchpointRequestDto`.
- Żaden endpoint nie zwraca encji. `PasswordHash` nie istnieje w żadnym DTO, co sprawdza asercja w teście integracyjnym. Wejściowe DTO nie zawierają `Id` ani `UserId`, co chroni przed over-postingiem.
- `TransitRadar.Application/Mappings/TransitRadarMappingProfile.cs` (AutoMapper) **spłaszcza VO**: `UserName.Value → login`, `Coordinates.Lat/Lon → lat/lon`, `DelayThreshold.Seconds → delayThresholdSeconds`.
- Test `MappingProfile_IsValid` wywołuje `AssertConfigurationIsValid()`, więc każde niezmapowane pole wywali build testów.

### [5 pkt] Trwała baza z ORM

- **EF Core 8 + SQLite** (`TransitRadar.Infrastructure/Persistence`).
- `AppDbContext` + `IEntityTypeConfiguration` w `Configurations/`:
  - `UserName` → kolumna przez `HasConversion(vo => vo.Value, raw => new UserName(raw))` z unikalnym indeksem,
  - `GeoCoordinates` → **`ComplexProperty`** (typy złożone EF 8, kolumny `Lat` i `Lon`), czyli VO bez własnego klucza,
  - `DelayThreshold` → `HasConversion` na kolumnę `DelayThresholdSeconds`,
  - `FilteredLines` → konwersja listy na tekst `"6,12"` z `ValueComparer`, żeby EF wykrywał zmiany w liście,
  - relacja `User 1–N Watchpoint` (kaskadowe usuwanie), unikalny indeks `(UserId, StopId)`,
  - konwencja `DateTime` → zawsze UTC (SQLite gubi `Kind`).
- Repozytoria `EfUserRepository` i `EfWatchpointRepository` implementują interfejsy z warstwy Domain (`IUserRepository`, `IWatchpointRepository`), więc Application zna tylko interfejsy.
- Migracja: `Persistence/Migrations/…_InitialCreate.cs` (`dotnet ef migrations add InitialCreate --project TransitRadar.Infrastructure --startup-project TransitRadar.Api --output-dir Persistence/Migrations`), stosowana automatycznie przy starcie.

---

## V.6 Część 3 – Agregator ZTM, cache, BBox, CRUD (15 pkt)

### [5 pkt] Dwupoziomowy cache

Plik `TransitRadar.Infrastructure/Ztm/CachedZtmDataProvider.cs` (implementuje `IZtmDataProvider` z Application).

| Dane | Poziom 1 (RAM, `IMemoryCache`) | Poziom 2 (plik) | Źródło |
|---|---|---|---|
| słownik przystanków | **TTL 24 h** | `cache/stops.json`, ważny 24 h; przy awarii ZTM używana jest też przeterminowana kopia | ZTM |
| pozycje GPS (`gpsPositions?v=2`) | **TTL 15 s** | – | ZTM |
| odjazdy z przystanku | TTL 15 s na każdy `stopId` | – | ZTM |

Dodatkowo:

- `SemaphoreSlim` na klucz cache chroni przed *cache stampede*: przy wielu równoległych żądaniach do ZTM idzie tylko jedno.
- Każde źródło ma timeout (`RequestTimeoutSeconds = 10`) i listę zapasowych adresów (§12).
- Wszystkie TTL i adresy są konfigurowalne w `appsettings.json` → sekcja `Ztm`.

Zmierzone na żywo:

| Sytuacja | Czas odpowiedzi |
|---|---|
| pierwsze żądanie (timeout martwego hosta, potem fallback do drugiego źródła i zapis pliku) | ~10,8 s |
| każde kolejne (RAM) | **0,019 s** |
| restart serwera (odczyt z pliku) | brak zapytania do ZTM |

### [5 pkt] `GET /api/ztm/viewport?minLat&maxLat&minLon&maxLon`

- `GetMapViewportQuery` tworzy VO `BoundingBox` (błędny prostokąt → 400) i filtruje przystanki oraz pojazdy warunkiem `minLat ≤ lat ≤ maxLat ∧ minLon ≤ lon ≤ maxLon` (`BoundingBox.Contains`). Dane pochodzą wyłącznie z cache.
- Odpowiedź: `{ stops, vehicles, isStopListTruncated, isVehicleDataAvailable }`.
- Zabezpieczenie: maksymalnie 1500 przystanków na odpowiedź.
- Jeśli GPS jest chwilowo niedostępny, przystanki i tak wracają, a flaga `isVehicleDataAvailable = false`.
- Opcjonalny parametr `includeVehicles=false`.

### [5 pkt] CRUD `/api/watchpoints` z agregacją odjazdów

| Metoda | Działanie |
|---|---|
| `GET` | `GetUserWatchpointsWithLiveDelaysQuery`, opisane niżej |
| `POST` | `CreateWatchpointCommand`. **Współrzędne bierze ze słownika ZTM** (klient nie może podrobić położenia). Gdy ZTM jest niedostępny, przyjmuje `lat`/`lon` z żądania, jeśli są podane. Nieznany `stopId` → 404, duplikat przystanku → 409, poprawne utworzenie → 201 |
| `PUT /{id}` | zmiana etykiety, progu i linii → 200 |
| `DELETE /{id}` | usunięcie → 204 |
| cudzy punkt | 404, żeby nie zdradzać, że istnieje |

Jak działa `GET /api/watchpoints`:

1. Pobiera punkty użytkownika z bazy.
2. **Równolegle** (`Task.WhenAll`) pobiera dla każdego odjazdy z ZTM.
3. Filtruje kursy po `FilteredLines` (`Watchpoint.IsLineObserved`).
4. Oznacza `isAlertExceeded: true`, gdy `DelayThreshold.IsExceededBy(delayInSeconds)`.
5. Dokleja `stopName` ze słownika przystanków, `alertCount` i `isLiveDataAvailable` (gdy ZTM nie odpowiada, karta nadal się wyświetla).

---

## V.7 Część 4 – Architektura SPA, routing, stan (15 pkt)

### [5 pkt] Komponenty i multikomponent

Wszystkie komponenty to silnie typowane `.tsx`. **Multikomponent**, zgodnie z wzorcem Lifting State Up oraz *Props Down / Callbacks Up*:

```
WatchpointBoard (rodzic – stan: editingId, busyId, errorById)
├── WatchpointCard   (potomek 1)  props: watchpoint, isBusy  ↑ onEdit(id), onDelete(id), onShowOnMap(wp)
│     └── children   ← projekcja treści: DeparturesTable albo WatchpointEditForm
└── WatchpointEditForm (potomek 2) props: initialValues, isSaving, errorMessage  ↑ onSubmit(values), onCancel()
```

- `src/components/watchpoints/WatchpointBoard.tsx` trzyma stan współdzielony przez rodzeństwo (który punkt jest edytowany, który jest w trakcie zapisu) i decyduje, co **wstawić jako `children`** do karty.
- `WatchpointCard.tsx` niczego nie modyfikuje: emituje zdarzenia przez callbacki i renderuje `children` w swoim ciele.
- Druga, niezależna projekcja treści to `src/components/ui/Panel.tsx` ze „slotami”: `title`, `subtitle`, `actions`, `footer` jako `ReactNode` plus `children`.

### [3 pkt] Routing – React Router v7

`src/App.tsx` plus `BrowserRouter` w `main.tsx`:

| Trasa | Zawartość |
|---|---|
| `/` | przekierowanie na `/radar` |
| `/login` | logowanie i rejestracja |
| `/radar` | mapa OSM z panelem odjazdów |
| `/my-watchpoints` | dashboard CRUD, chroniony przez `RequireAuth` (niezalogowany trafia na `/login` z zapamiętaniem trasy) |
| `*` | 404 |

Wspólny layout z nawigacją (`NavLink`) i `<Outlet/>` jest w `src/components/layout/AppLayout.tsx`.

### [7 pkt] Zustand + TanStack Query

- `src/stores/authStore.ts`: Zustand z middleware **`persist`** → `localStorage` (klucz `transit-radar-auth`). Przechowuje `token`, `user` i `expiresAt` oraz akcje `setAuth` i `logout`.
- `src/stores/radarStore.ts`: stan klienta mapy (wybrany przystanek, śledzony pojazd, żądanie wycentrowania).
- `src/api/apiClient.ts` → **`apiFetch`**:
  - pobiera token przez `useAuthStore.getState().token`,
  - dokleja `Authorization: Bearer <token>`,
  - przy **401 automatycznie wylogowuje** (`logout()`),
  - przekazuje komunikat `error` z API, obsługuje 204,
  - zgłasza błąd sieci jako `ApiError(status 0)`.
- `useQuery`:
  - viewport (`useZtmViewport`),
  - odjazdy przystanku,
  - pozycja śledzonego pojazdu,
  - lista punktów – `useZtmWatchpoints`, z kluczem `['watchpoints', userId]` i odświeżaniem co 20 s.
- `useMutation` (create/update/delete) → `onSuccess: queryClient.invalidateQueries({ queryKey: ['watchpoints'] })`.
- Globalny `QueryClient` w `main.tsx` nie ponawia zapytań dla 400/401/403/404.

---

## V.8 Część 5 – Mapa OSM, leniwe ładowanie BBox, odcięcie zoomu (15 pkt)

### [5 pkt] Wizualizacja na OpenStreetMap

`src/components/map/RadarMap.tsx` (Leaflet + react-leaflet 5):

- **Przystanki** to `CircleMarker` z `preferCanvas` (rysowane na canvasie, więc setki znaczników nie blokują DOM). Obserwowane mają czerwoną obwódkę, wybrany jest niebieski.
- **Pojazdy** to `Marker` z `divIcon` z numerem linii: tramwaje na niebiesko, autobusy na czerwono (`vehicleIcons.ts`). Popup pokazuje kierunek, numer pojazdu, prędkość i opóźnienie.
- **Popup przystanku** (`StopPopupContent.tsx`):
  - przycisk „Pokaż najbliższe odjazdy” wypełnia panel boczny tabelą,
  - dla zalogowanego jest **formularz szybkiego dodania** do obserwowanych (etykieta, próg, linie),
  - dla niezalogowanego jest link do logowania.

### [5 pkt] Leniwe ładowanie Viewport BBox

- `src/components/map/MapViewportListener.tsx`: `useMapEvents({ moveend, zoomend })` plus jednorazowy odczyt po zamontowaniu. Granice (`getSouth/North/West/East`) są zaokrąglane do 4 miejsc, żeby klucze zapytań były stabilne.
- `src/hooks/useMapViewport.ts`: stan BBox z **debouncingiem 300 ms**, więc przeciąganie mapy daje jedno zapytanie, a nie kilkadziesiąt.
- `useZtmViewport` (TanStack Query) pobiera `/api/ztm/viewport` tylko dla bieżącego wycinka:
  - `placeholderData: keepPreviousData` – bez migotania,
  - `refetchInterval: 15 s` – pojazdy się przesuwają.

### [5 pkt] Zoom Cutoff

- `STOPS_MIN_ZOOM = 14` i `isZoomCutOff(zoom)` w `useMapViewport.ts`. Flaga ustawia się **natychmiast**, bez czekania na debounce.
- Zapytanie: `enabled: isQueryEnabled`, czyli `zoom >= 14`.
- Przy odcięciu `RadarMap` nie renderuje znaczników i pokazuje `role="alert"`: **„Mapa jest zbyt oddalona – przybliż ją do widoku dzielnicy, aby załadować przystanki”**, a w stopce „Zapytania wstrzymane”.
- Sprawdzone ręcznie w przeglądarce oraz testem E2E: po oddaleniu nie wychodzi żadne nowe żądanie `/api/ztm/viewport`.

---

## V.9 Część 6 – Hooki, callback ref, tabele, Tailwind (10 pkt)

### [3 pkt] Własne hooki (`src/hooks/`)

- **`useMapViewport`** – BBox, debouncing, flaga odcięcia zoomu, `isQueryEnabled`, czyszczenie timera przy odmontowaniu.
- **`useZtmWatchpoints`** – zapytanie i trzy mutacje z inwalidacją cache.
- **`useZtmViewport`, `useStopDepartures`, `useTrackedVehicle`** – zapytania ZTM z interwałami odświeżania.
- **`useDelayHighlightRef`** – opisany niżej.

### [3 pkt] Callback ref z funkcją czyszczącą (React 19)

`src/hooks/useDelayHighlightRef.ts` zwraca `useCallback((node) => { …; return () => cleanup })`. Gdy `delayInSeconds > thresholdSeconds`:

- dodaje do węzła `<tr>` klasy Tailwind (`bg-red-50`, `text-red-900`, `font-semibold`, czerwony pasek z lewej przez `shadow-[inset…]`),
- ustawia `data-delay-alert="true"`,
- ustawia podpowiedź `title`.

Zwracana **funkcja czyszcząca** (nowość React 19) zdejmuje to wszystko, kiedy zmieni się próg lub opóźnienie albo wiersz zniknie. Hook jest używany w `src/components/departures/DepartureRow.tsx`. Test „zdejmuje wyróżnienie po zmianie progu” w `DeparturesTable.spec.tsx` sprawdza właśnie cleanup.

### [4 pkt] TanStack Table + Tailwind

- `src/components/departures/DeparturesTable.tsx` (`@tanstack/react-table` 8):
  - kolumny: linia, kierunek, rozkład, prognoza, opóźnienie, pojazd,
  - **sortowanie** kliknięciem w nagłówek; opóźnienie sortuje się domyślnie **malejąco** (`sortDescFirst`), domyślne sortowanie jest po prognozie przyjazdu; nagłówki mają `aria-sort`,
  - **filtrowanie tekstowe** (`globalFilterFn`) po linii, kierunku lub numerze pojazdu,
  - kliknięcie wiersza włącza śledzenie pojazdu.
- Tailwind CSS v4 przez `@tailwindcss/vite` (`@import "tailwindcss"` i własny kolor `--color-ztm-500` w `src/index.css`).
- **Split-View** w `RadarPage.tsx`: `lg:grid-cols-[minmax(0,1fr)_minmax(380px,460px)]`, czyli mapa po lewej, a panel odjazdów i punktów po prawej. Na mobile panele układają się pionowo.

---

## V.10 Część 7 – Testy automatyczne (10 pkt)

### Backend – xUnit (32 testy ✅) – `dotnet test`

**`TransitRadar.Tests/ValueObjectsAndCqrsTests.cs`** (unit):

- `UserName`: normalizacja, równość strukturalna, 4 przypadki odrzucenia,
- `GeoCoordinates`: równość, 5 punktów poza Trójmiastem, wartości graniczne,
- `DelayThreshold`: zakres i `IsExceededBy`,
- `BoundingBox`: krawędzie włącznie i odwrócony zakres,
- `GetMapViewportQuery`: filtrowanie przystanków i pojazdów w BBox (fałszywy dostawca ZTM), pominięcie pojazdów,
- `RegisterUserCommand`: duplikat → `ConflictException`, krótkie hasło,
- `GetUserWatchpointsWithLiveDelaysQuery`: filtrowanie linii, `isAlertExceeded`, `alertCount`,
- `CreateWatchpointCommand`: współrzędne ze słownika ZTM, duplikat, nieznany przystanek,
- `MappingProfile_IsValid`.

**`TransitRadar.Tests/AuthAndWatchpointsApiTests.cs`** (integracyjne, `WebApplicationFactory<Program>` przez `TransitRadarApiFactory`: osobny plik SQLite w `/tmp`, klucz JWT przez `UseSetting`, ZTM podmieniony na `FakeZtmDataProvider`, czyli testy nie potrzebują internetu):

- **`GET /api/watchpoints` bez tokena → 401, po register + login z Bearer → 200**,
- token ma `alg = HS256`, `sub`, `unique_name`, przyszłe `exp`,
- podrobiony podpis → 401,
- duplikat → 409, krótkie hasło → 400, złe hasło → 401,
- pełny CRUD z agregacją alertów i walidacją progu (400), brak `passwordHash` w odpowiedzi,
- izolacja użytkowników (cudzy punkt → 404),
- `/api/ztm/viewport` zwraca tylko obiekty z BBox,
- Swagger zawiera schemat `BearerAuth`.

### Frontend (host React) – Vitest + Testing Library (23 testy ✅) – `npm test`

- **`src/hooks/useMapViewport.spec.ts`**:
  - `isZoomCutOff` (13 → blokada, 14 → zgoda),
  - zaokrąglanie BBox,
  - aktualizacja granic po debounce (fałszywe timery),
  - łączenie szybkich ruchów w jedną aktualizację,
  - natychmiastowe odcięcie przy zoom 13,
  - stabilna referencja stanu.
- **`src/components/watchpoints/WatchpointCard.spec.tsx`**:
  - etykieta, nazwa przystanku, słupek, próg, linie, najbliższy estymowany odjazd,
  - ostrzeżenie o opóźnieniu, brak ostrzeżenia, komunikat o braku danych ZTM,
  - **emisja `onEdit` / `onDelete` z id** po kliknięciu (`userEvent`),
  - blokada przycisków,
  - projekcja `children` z wyróżnieniem kursu ponad progiem.
- `src/components/departures/DeparturesTable.spec.tsx` (dodatkowy): sortowanie malejąco po opóźnieniu, filtr tekstowy, callback ref z cleanupem, callback wyboru kursu.
- `src/api/apiClient.spec.ts` (dodatkowy): nagłówek Bearer z Zustand, auto-logout po 401, komunikaty błędów, 204, zapis tokena w `localStorage`.
- `src/mfe/VueRadarHost.spec.tsx` (MFE): montowanie remote na węźle DOM z tokenem z Zustand, przekazanie nowych propsów przez `update()` bez ponownego montowania, `unmount()` przy odmontowaniu hosta, mapa zapasowa przy niedostępnym `remoteEntry.js`.

### Mikrofrontend (remote Vue) – Vitest + @vue/test-utils (12 testów ✅) – `npm test` w `transit-remote-vue`

Sekcja 7 wymaga, żeby każdy mikrofrontend miał własne testy w swojej technologii:

- `src/composables/useMapViewport.spec.ts`: odcięcie zoomu, zaokrąglanie BBox, debounce, anulowanie timera po zniszczeniu `effectScope`,
- `src/directives/vDelayBadge.spec.ts`: wyróżnienie ponad progiem, zdjęcie wyróżnienia w hooku `updated`, globalna rejestracja przez wtyczkę,
- `src/stores/bridgeStore.spec.ts` (Pinia): przyjmowanie propsów hosta, stabilna referencja listy obserwowanych, przekazywanie zdarzeń do callbacków hosta,
- `src/mountRadarMap.spec.ts`: adapter montuje aplikację Vue z izolowanymi stylami, `update()` zmienia stan bez ponownego montowania, `unmount()` sprząta kontener.

### E2E – Playwright + Page Object Model (5 testów ✅) – `npm run test:e2e`

- **`e2e/pages/RadarPage.ts`** – klasa POM:
  - lokatory semantyczne `getByPlaceholder`, `getByRole`, `getByTestId`,
  - metody biznesowe `registerAndLogin`, `addWatchpoint`, `watchpointCard(label)`, `departuresTableOf(label)`, `zoomOut/zoomIn`,
  - **zero wywołań `expect`** w klasie.
- **`e2e/radar.spec.ts`**:
  1. rejestracja → logowanie → dodanie przystanku 2019 z liniami „6, 12” → karta z „Miszewskiego”, chipy linii i **tabela odjazdów** są widoczne,
  2. ponowne dodanie tego samego przystanku pokazuje komunikat 409,
  3. `/my-watchpoints` bez logowania przekierowuje na `/login`,
  4. radar: mapa jest mikrofrontendem Vue (`data-mfe="transit_remote_vue"`); pierwsze żądanie BBox ma parametry `minLat/maxLat/minLon/maxLon`, liczba przystanków na mapie zgadza się z odpowiedzią API; po oddaleniu do zoomu < 14 widać alert i „Zapytania wstrzymane”, **nie wychodzi żadne nowe żądanie**, a po przybliżeniu znaczniki wracają,
  5. po zablokowaniu `remoteEntry.js` (`page.route(...).abort()`) host pokazuje własną mapę React i ona też ładuje przystanki.
- `playwright.config.ts` sam startuje remote Vue, backend i host na osobnych portach (`webServer`), ma trace i zrzut ekranu przy błędzie.

---

## V.11 Część 8 – Rozszerzenia bonusowe

### ✅ [5 pkt] Śledzenie pojazdu na żywo

1. Kliknięcie kursu w dowolnej tabeli odjazdów (panel przystanku na `/radar` lub karta punktu) wywołuje `radarStore.trackVehicle(...)`. Na `/my-watchpoints` aplikacja dodatkowo przechodzi na `/radar`.
2. `useTrackedVehicle` → `GET /api/ztm/vehicles/{vehicleId}` z `refetchInterval: 10 s` (backend bierze dane z 15-sekundowego cache GPS).
3. `src/components/map/TrackedVehicleLayer.tsx`:
   - `flyTo` na pierwszy odczyt, potem `panTo` przy każdej zmianie pozycji,
   - wyróżniony, pulsujący znacznik ze **strzałką obróconą o `direction`**,
   - **wektor kierunku jazdy** – przerywana linia 180 m w kierunku jazdy, liczona wzorem na punkt docelowy na sferze w `vehicleIcons.ts → destinationPoint`,
   - stała etykieta z **prędkością w km/h**, kierunkiem (np. „NW (315°)”) i opóźnieniem.
4. `TrackedVehiclePanel.tsx` pokazuje te dane w panelu bocznym i ma przycisk „Przestań śledzić”. Śledzony kurs jest obramowany w tabeli.

Sprawdzone ręcznie na prawdziwym tramwaju linii 12: mapa wycentrowała się na pojeździe, a strzałka i dane się zgadzały.

### ✅ [5 pkt] Docker Compose

Pliki:

- `docker-compose.yml`
- `TransitRadar.Api/Dockerfile` – multi-stage `sdk:8.0` → `aspnet:8.0`, użytkownik bez uprawnień root, wolumen `/data` na bazę SQLite i plik cache
- `transit-radar-web/Dockerfile` – `node:22-alpine` → `nginx:alpine`, adres API wstrzykiwany jako `ARG VITE_API_URL`
- `transit-radar-web/nginx.conf` – fallback SPA na `index.html`
- `transit-remote-vue/Dockerfile` + `nginx.conf` – trzeci kontener z mikrofrontendem mapy na porcie 5001 (nagłówki `Access-Control-Allow-Origin` dla `remoteEntry.js` i chunków); adres remote trafia do hosta jako `ARG VITE_RADAR_REMOTE_ENTRY`
- `.dockerignore`, `.env.example`

Klucz JWT pochodzi ze zmiennej `JWT_KEY` w `.env`, a compose odmawia startu bez niej. Kontener bazy danych nie jest potrzebny, bo SQLite to plik w wolumenie (zadanie wymaga osobnego kontenera tylko dla MongoDB i PostgreSQL).

**Stan weryfikacji:** `docker compose up --build` buduje i uruchamia wszystkie trzy kontenery.

- `http://localhost:5173` (web), `http://localhost:5001/remoteEntry.js` (remote) i `http://localhost:5081/swagger` (api) zwracają 200.
- Z originu `http://localhost:5173` przechodzą rejestracja (201), logowanie (200) i viewport z prawdziwego ZTM (200), więc CORS między kontenerami działa.
- `remoteEntry.js` ma nagłówek `Access-Control-Allow-Origin: *` i eksportuje `get`/`init` z Module Federation.

**Problem z `npm ci` w Dockerze i jego naprawa.** Pierwszy build kończył się błędem `Missing: @emnapi/core@2.0.0-beta.2 from lock file`. Lockfile wygenerowany na macOS nie zawierał wpisów `@emnapi/core` i `@emnapi/runtime`, które są zależnościami opcjonalnego pakietu `@rolldown/binding-wasm32-wasi` (bundler Vite 8). Na macOS nie przeszkadzało to `npm ci`, ale npm na Linuksie odrzucał taki lockfile. To błąd npm przy zależnościach opcjonalnych zależności i nie znika po `npm install` na macOS.

Naprawa: `npm install` uruchomiony w kontenerze `node:22-alpine` na istniejącym lockfile. Do `package-lock.json` obu frontendów doszły tylko dwa brakujące wpisy, a wersje pozostałych pakietów się nie zmieniły. Po tej zmianie `npm ci` działa na macOS i na Linuksie, testy przechodzą (host 23/23, remote 12/12), a build produkcyjny się udaje. Jeśli problem wróci po dodaniu paczek, wystarczy powtórzyć to polecenie z katalogu frontendu:

```bash
docker run --rm -v "$PWD:/w" -w /w node:22-alpine sh -c "npm install --ignore-scripts && rm -rf node_modules" && npm ci
```

### ✅ [15 pkt] Micro-Frontends (Vite Module Federation)

Zrealizowany wariant poliglotyczny z sekcji 7 zadania: **host React 19 + Zustand** i **remote Vue 3.5 + Pinia + Leaflet** z interaktywnym radarem OSM.

```
 przeglądarka  http://localhost:5173  (host – transit-radar-web, React 19)
 ┌──────────────────────────────────────────────────────────────────────────────┐
 │  RadarPage → <VueRadarHost/> (useRef + useEffect)                            │
 │     │ 1. import('transit_remote_vue/mountRadarMap')  ── runtime, przez sieć ──┼──► http://localhost:5001/remoteEntry.js
 │     │ 2. mountRadarMap(div, props)  →  { update, unmount }                    │       (remote – transit-remote-vue, Vue 3.5)
 │     │ 3. każdy render hosta → handle.update(props)                            │
 │     ▼                                                                         │
 │  <div> ◄── createApp(RadarMapWidget) + Pinia + VueQueryPlugin + v-delay-badge │
 │                                                                               │
 │  host → remote (props):  apiBaseUrl, jwtToken, isAuthenticated,               │
 │                          watchedStopIds, selectedStopId, focusedVehicleId,    │
 │                          focusTarget, delayThresholdSeconds                   │
 │  remote → host (callbacki): onStopSelect(stop), onWatchStop(stop)             │
 └──────────────────────────────────────────────────────────────────────────────┘
```

**Wtyczka.** Użyłem `@module-federation/vite` 1.24, bo oficjalnie wspiera Vite 8 (peer `^8.0.0`). `@originjs/vite-plugin-federation` z instrukcji nie był aktualizowany od stycznia 2026, czyli sprzed Vite 8 opartego na Rolldownie. Format konfiguracji jest analogiczny jak w zadaniu.

**Remote (`transit-remote-vue/`):**

- `vite.config.ts` – `federation({ name: 'transit_remote_vue', filename: 'remoteEntry.js', exposes: { './mountRadarMap': './src/mountRadarMap.ts' } })`, port 5001, `build.target: 'esnext'`, CORS włączony.
- `src/mountRadarMap.ts` – **adapter montujący** zgodny z przykładem z zadania, rozszerzony o `update()`:
  - tworzy w kontenerze hosta izolowany `<style>` (CSS Leafleta i widżetu wczytane jako `?inline`, żeby nie zależeć od globalnych stylów hosta),
  - `createApp(RadarMapWidget)` + `createPinia()` + `VueQueryPlugin` (z własnym `QueryClient`) + wtyczka dyrektyw,
  - `update(props)` przekazuje nowe dane do magazynu Pinia **bez ponownego montowania** (mapa nie migocze i nie traci pozycji),
  - `unmount()` odmontowuje Vue, czyści cache zapytań i usuwa węzły DOM.
- `src/stores/bridgeStore.ts` (**Pinia**) – jawny mostek: przechowuje stan od hosta, deduplikuje listę obserwowanych przystanków (nowa tablica z Reacta przy każdym renderze nie wymusza przerysowania), wywołuje callbacki hosta.
- `src/components/RadarMapWidget.vue` (`<script setup lang="ts">`):
  - Leaflet z `preferCanvas`,
  - leniwe ładowanie BBox: composable `useMapViewport` z debounce 300 ms i `@tanstack/vue-query` z `enabled` zależnym od zoomu,
  - **odcięcie zoomu < 14** z tym samym komunikatem,
  - znaczniki przystanków i pojazdów, popup z przyciskami „Pokaż najbliższe odjazdy” (→ `onStopSelect`) i „Obserwuj przystanek” (→ `onWatchStop`),
  - **śledzenie pojazdu** (strzałka obrócona o `direction`, wektor kierunku, prędkość, odświeżanie co 10 s),
  - `ResizeObserver` → `invalidateSize()`,
  - otwarty popup jest przywracany po odświeżeniu danych.
- `src/directives/vDelayBadge.ts` – własna dyrektywa **`v-delay-badge="{ delay, threshold }"`** (hooki `mounted`/`updated`/`beforeUnmount`), rejestrowana wtyczką `radarDirectivesPlugin` w adapterze. Koloruje opóźnienie śledzonego pojazdu względem najniższego progu użytkownika.
- `index.html` + `src/main.ts` – tryb samodzielny remote'u (do niezależnego developmentu).

**Host (`transit-radar-web/`):**

- `vite.config.ts` – `federation({ name: 'transit_host_react', remotes: { transit_remote_vue: { type: 'module', entry: VITE_RADAR_REMOTE_ENTRY, … } } })`. W Vitest wtyczka jest wyłączana, żeby testy jednostkowe nie potrzebowały działającego remote'u.
- `src/mfe/remotes.d.ts` – deklaracja typów modułu `transit_remote_vue/mountRadarMap`.
- `src/mfe/radarBridge.ts` – kontrakt mostka po stronie hosta.
- `src/mfe/loadRadarRemote.ts` – leniwy, jednorazowy `import()` z możliwością ponowienia po błędzie oraz flagą `VITE_RADAR_REMOTE=off`.
- `src/mfe/VueRadarHost.tsx` – komponent z przykładu w zadaniu, ale bez ponownego montowania przy każdej zmianie propsów:
  - `useEffect([], …)` montuje remote raz na fizycznym `<div ref>`,
  - kolejny `useEffect` przekazuje bieżące propsy przez `handle.update()`,
  - cleanup wywołuje `unmount()`,
  - token JWT pochodzi z magazynu Zustand,
  - **gdy `remoteEntry.js` jest nieosiągalny, renderuje mapę React (`RadarMap`) jako fallback**, więc awaria jednego mikrofrontendu nie psuje aplikacji.
- `src/pages/RadarPage.tsx` – przekazuje do mapy obserwowane przystanki, wybrany przystanek, śledzony pojazd i żądania wycentrowania z `radarStore`. Callbacki z Vue wybierają przystanek w panelu odjazdów albo dodają go do obserwowanych przez `useMutation`.

**Weryfikacja:**

- Ręcznie w przeglądarce (dev i build produkcyjny hosta):
  - mapa ładuje się z portu 5001 (`data-mfe-status="ready"`),
  - przystanek obserwowany w React ma czerwoną obwódkę w Vue,
  - kliknięcie kursu w tabeli React centruje mapę Vue na pojeździe,
  - przycisk w popupie Vue wypełnia panel odjazdów w React,
  - konsola jest bez błędów.
- Testy: remote 12, `VueRadarHost.spec.tsx` 3, E2E 2 (mapa MFE oraz fallback).

Uruchamianie remote'u zgodnie z instrukcją (`vite build && vite preview --port 5001`) zapewnia skrypt `npm run serve:remote`.

---

## V.12 Rozbieżności między treścią zadania a rzeczywistym API ZTM

Wykryte podczas implementacji (21.11.2026). Rozwiązanie jest odporne na obie wersje.

| Zasób z zadania | Stan faktyczny | Obsługa w projekcie |
|---|---|---|
| `https://ckan.multimediagdansk.pl/.../stops.json` (format `{"RRRR-MM-DD": {"stops": [...]}}`) | host **nie odpowiada** (timeout połączenia) | ZTM pyta kolejno: oryginalny URL, potem **`https://ckan2.multimediagdansk.pl/stops?date={date}`** (format płaski `{"lastUpdate", "stops": [...]}`). `ZtmJsonParser.ParseStops` obsługuje **oba formaty** |
| `https://ckan2.multimediagdansk.pl/delays?stopId={id}` (kolekcja `delay`) | zwraca **404** | fallback do **`/departures?stopId={id}`** (kolekcja `departures`, te same pola plus `routeShortName`, `status`). Parser czyta `delay` lub `departures` |
| typy pól | `vehicleCode` raz jest liczbą, raz napisem; `delayInSeconds` bywa `null`; `routeId` to liczba | parser na `JsonElement` z tolerancją typów (liczba lub tekst, `null`) |

Adresy są w `appsettings.json` (`Ztm:StopsUrls`, `Ztm:DeparturesUrls`), więc gdy ZTM przywróci stare endpointy, nic nie trzeba zmieniać. System po prostu użyje pierwszego działającego.

---

## V.13 Kontrakt REST API

| Metoda | Ścieżka | Auth | Opis | Kody |
|---|---|---|---|---|
| POST | `/api/auth/register` | – | `{login, password}` → `AuthUserDto` | 201, 400, 409 |
| POST | `/api/auth/login` | – | `{login, password}` → `{token, expiresAt, user}` | 200, 401 |
| GET | `/api/ztm/viewport?minLat&maxLat&minLon&maxLon[&includeVehicles]` | – | przystanki i pojazdy w BBox | 200, 400, 503 |
| GET | `/api/ztm/stops/{stopId}/departures` | – | odjazdy z przystanku | 200, 503 |
| GET | `/api/ztm/vehicles/{vehicleId}` | – | pozycja GPS pojazdu | 200, 404 |
| GET | `/api/watchpoints` | Bearer | punkty z odjazdami na żywo i alertami | 200, 401 |
| POST | `/api/watchpoints` | Bearer | `{stopId, customLabel, delayThresholdSeconds, filteredLines?, lat?, lon?}` | 201, 400, 401, 404, 409 |
| PUT | `/api/watchpoints/{id}` | Bearer | `{customLabel, delayThresholdSeconds, filteredLines?}` | 200, 400, 401, 404 |
| DELETE | `/api/watchpoints/{id}` | Bearer | usunięcie | 204, 401, 404 |

Format błędu: `{"error": "komunikat", "status": 409}`.

---

## V.14 Mapa wymagań → pliki

| Pkt | Wymaganie | Gdzie |
|---|---|---|
| 4 | Rejestracja + hash, 409/400 | `Application/Auth/Commands/RegisterUserCommand.cs`, `Infrastructure/Security/AuthServices.cs`, `Api/ExceptionHandling/ApiExceptionHandler.cs` |
| 4 | Logowanie, JWT HS256, User Secrets | `Application/Auth/Commands/LoginUserCommand.cs`, `Infrastructure/Security/AuthServices.cs` (`JwtTokenGenerator`), `Api/TransitRadar.Api.csproj` (`UserSecretsId`) |
| 4 | `[Authorize]`, CORS | `Api/Program.cs`, `Api/Controllers/WatchpointsController.cs` |
| 3 | Swagger + BearerAuth | `Api/Program.cs` (`AddSwaggerGen`) |
| 5 | Warstwy + VO | `TransitRadar.Domain/**` |
| 5 | CQRS + MediatR, cienkie kontrolery | `Application/*/Commands`, `Application/*/Queries`, `Api/Controllers/*` |
| 5 | DTO + AutoMapper | `Application/DTOs/*`, `Application/Mappings/TransitRadarMappingProfile.cs` |
| 5 | EF Core + repozytoria | `Infrastructure/Persistence/**` |
| 5 | Cache 24 h / 15 s (RAM + plik) | `Infrastructure/Ztm/CachedZtmDataProvider.cs`, `appsettings.json → Ztm` |
| 5 | Endpoint BBox | `Application/Ztm/Queries/GetMapViewportQuery.cs`, `Domain/ValueObjects/BoundingBox.cs`, `Api/Controllers/ZtmController.cs` |
| 5 | CRUD + `isAlertExceeded` | `Application/Watchpoints/**`, `Api/Controllers/WatchpointsController.cs` |
| 5 | Multikomponent + children | `web/src/components/watchpoints/WatchpointBoard.tsx`, `WatchpointCard.tsx`, `WatchpointEditForm.tsx`, `ui/Panel.tsx` |
| 3 | Routing | `web/src/App.tsx`, `components/layout/AppLayout.tsx`, `RequireAuth.tsx` |
| 7 | Zustand + apiFetch + Query/Mutation | `web/src/stores/authStore.ts`, `api/apiClient.ts`, `hooks/useZtmWatchpoints.ts`, `hooks/useZtmQueries.ts` |
| 5 | Mapa, markery, popupy | `web/src/components/map/RadarMap.tsx`, `StopPopupContent.tsx`, `vehicleIcons.ts` |
| 5 | Lazy BBox | `web/src/components/map/MapViewportListener.tsx`, `hooks/useMapViewport.ts`, `hooks/useZtmQueries.ts` |
| 5 | Zoom cutoff | `web/src/hooks/useMapViewport.ts`, `components/map/RadarMap.tsx` |
| 3 | Custom hook | `web/src/hooks/*` |
| 3 | Callback ref z cleanup | `web/src/hooks/useDelayHighlightRef.ts`, `components/departures/DepartureRow.tsx` |
| 4 | TanStack Table + Tailwind | `web/src/components/departures/DeparturesTable.tsx`, `pages/RadarPage.tsx`, `index.css` |
| 3 | Testy backendu | `TransitRadar.Tests/*` |
| 3 | Vitest + RTL | `web/src/hooks/useMapViewport.spec.ts`, `components/watchpoints/WatchpointCard.spec.tsx` (+2 dodatkowe) |
| 4 | Playwright POM | `web/e2e/pages/RadarPage.ts`, `web/e2e/radar.spec.ts`, `web/playwright.config.ts` |
| +5 | Śledzenie GPS | `web/src/components/map/TrackedVehicleLayer.tsx`, `departures/TrackedVehiclePanel.tsx`, `Application/Ztm/Queries/GetVehiclePositionQuery.cs` |
| +15 | Micro-Frontends | `transit-remote-vue/src/mountRadarMap.ts`, `transit-remote-vue/vite.config.ts`, `transit-remote-vue/src/stores/bridgeStore.ts`, `transit-remote-vue/src/components/RadarMapWidget.vue`, `transit-remote-vue/src/directives/vDelayBadge.ts`, `web/src/mfe/VueRadarHost.tsx`, `web/vite.config.ts` |
| +5 | Docker | `docker-compose.yml`, `TransitRadar.Api/Dockerfile`, `transit-radar-web/Dockerfile`, `transit-remote-vue/Dockerfile`, `nginx.conf` (×2) |

### Konwencja kodu

Zgodnie z Twoim wymaganiem kod jest **bez komentarzy**. Intencję wyrażają nazwy, małe funkcje i Value Objects. Jedyny wyjątek to automatyczny znacznik `// <auto-generated />` w plikach migracji EF, który narzędzia traktują jako sygnał „kod generowany”. Wygenerowane przez `dotnet ef` komentarze `/// <inheritdoc />` usunąłem.

---

# CZĘŚĆ VI. MIKROFRONTENDY – NOTATKA TECHNICZNA

Jak działa bonus Micro-Frontends (+15 pkt): budowa, przepływ w przeglądarce, strona Vue i strona React, komunikacja, CORS, testy, Docker. Oznaczenia „sekcja N” w tej części odnoszą się do rozdziałów VI.N.

## VI.1 O co chodzi w tym zadaniu

Mikrofrontendy to mikroserwisy przeniesione na interfejs. Zamiast jednej aplikacji SPA jest kilka niezależnych aplikacji. Każdą buduje się osobno i każda działa na swoim porcie, a przeglądarka składa je w całość **w czasie działania** (runtime), nie w czasie budowania.

Sekcja 7 zadania opisuje wariant **poliglotyczny**, czyli z różnymi frameworkami:

| Rola | Technologia | Za co odpowiada |
|---|---|---|
| **Host / Shell** | React 19 + Zustand + TanStack Query/Table | logowanie JWT, routing, sesja, CRUD punktów przesiadkowych, tabela odjazdów |
| **Remote** | Vue 3.5 + Pinia + Leaflet | interaktywny radar OSM: BBox, odcięcie przy zoomie < 14, przystanki, pojazdy, śledzenie GPS |

Tak właśnie podzieliłem projekt:

```
transit-radar-web/      host React, port 5173
transit-remote-vue/     remote Vue, port 5001
TransitRadar.Api/       backend, który odpytują OBIE aplikacje
```

Zadanie wymienia trzy trudności. Każdą rozwiązałem osobno:

1. **Brak zgodności silników.** Komponentu `.vue` nie da się wstawić do JSX jako `<VueMap/>`. Remote musi wystawić niskopoziomową funkcję `mount(container, props)` i `unmount()`, a host wywołuje ją na fizycznym węźle DOM. → sekcje 4 i 5
2. **Brak wspólnej reaktywności.** Zustand i Pinia nic o sobie nie wiedzą, więc token JWT, wybrany przystanek i śledzony pojazd trzeba przekazywać jawnym mostkiem. → sekcja 6
3. **Bundler i CORS.** Remote trzeba zbudować (`vite build && vite preview`), musi wysyłać nagłówki CORS i potrzebuje własnych testów. → sekcje 3, 8 i 9

---

## VI.2 Obraz całości

```
                     przeglądarka, origin http://localhost:5173
┌─────────────────────────────────────────────────────────────────────────┐
│  HOST: React 19                                                         │
│                                                                         │
│  authStore (Zustand, token JWT)      radarStore (Zustand, przystanek,   │
│                                                 pojazd, focusTarget)    │
│                 │                                     │                 │
│                 └───────────────┬─────────────────────┘                 │
│                                 ▼                                       │
│  RadarPage ──props──► VueRadarHost.tsx                                  │
│                         │ useRef: fizyczny <div>                        │
│                         │ useEffect: import('transit_remote_vue/...')   │
│                         │                                               │
│                         │ mountRadarMap(div, props)   ──────┐           │
│                         │ handle.update(props)        ──────┤           │
│                         │ handle.unmount()            ──────┤           │
│                         │                                   ▼           │
│              ┌──────────┴────────────────────────────────────────────┐  │
│              │  REMOTE: Vue 3.5, osobna instancja createApp()        │  │
│              │  bridgeStore (Pinia) ◄── apply(props)                 │  │
│              │  RadarMapWidget.vue + Leaflet + vue-query             │  │
│              │      │ kliknięcie przystanku                          │  │
│              │      └── bridge.selectStop() ──► props.onStopSelect() │  │
│              └───────────────────────────────────────────────────────┘  │
└────────────────────────────────┬───────────────────────────┬────────────┘
                                 │ fetch + Bearer            │ GET remoteEntry.js
                                 ▼                           ▼  i chunki JS
                 TransitRadar.Api :7081 / :5081    serwer remote :5001
                                                   (vite preview / nginx)
```

Najważniejsze zasady:

- **Remote nie dostaje własnej strony.** Rysuje się w `<div>`, który przygotował React.
- **Dane w dół płyną propsami, a zdarzenia w górę callbackami.** Jest jeden kontrakt typów, `RadarBridgeProps`.
- **Remote sam pobiera dane mapy z API**, ale token dostaje od hosta. Logowanie i sesja zostają tylko po stronie Reacta.
- **Gdy remote jest niedostępny**, host pokazuje własną mapę w React (`RadarMap`). Aplikacja działa dalej.

---

## VI.3 Module Federation – jak kod trafia z jednej aplikacji do drugiej

### 3.1 Wtyczka

Używam `@module-federation/vite` w wersji 1.24. Zadanie dopuszcza też `@originjs/vite-plugin-federation`, ale nie wybrałem jej, bo projekt stoi na **Vite 8**, a wtyczka originjs nie jest już rozwijana pod nowe wersje Vite. `@module-federation/vite` to oficjalna implementacja zespołu Module Federation i obsługuje Vite 8. Działa też z nim w trybie dev, a nie tylko po buildzie.

### 3.2 Remote wystawia moduł – `transit-remote-vue/vite.config.ts`

```ts
federation({
  name: 'transit_remote_vue',
  filename: 'remoteEntry.js',
  exposes: {
    './mountRadarMap': './src/mountRadarMap.ts',
  },
  dts: false,
})
```

- `name` to globalna nazwa kontenera. Host musi użyć dokładnie tej samej.
- `filename` to manifest, który zbudowany remote wystawia pod `http://localhost:5001/remoteEntry.js`. Plik eksportuje funkcje `init` i `get`. Sprawdziłem to w Dockerze: `Object.keys(await import('.../remoteEntry.js'))` zwraca `["get", "init"]`.
- `exposes` wystawia na zewnątrz **jeden** moduł, czyli adapter montujący. Host nie widzi komponentów Vue, tylko funkcję. To jest właściwa granica między aplikacjami.
- `dts: false` wyłącza generowanie typów przez sieć. Typy opisuję ręcznie (sekcja 4.4), bo tak jest prościej i bardziej przewidywalnie.

Serwer remote ma włączone `cors: true` w `server` i w `preview`, bo host jest na innym originie (5173).

### 3.3 Host konsumuje moduł – `transit-radar-web/vite.config.ts`

```ts
federation({
  name: 'transit_host_react',
  remotes: {
    transit_remote_vue: {
      type: 'module',
      name: 'transit_remote_vue',
      entry: radarRemoteEntry,
      entryGlobalName: 'transit_remote_vue',
      shareScope: 'default',
    },
  },
  shared: {},
  dts: false,
})
```

- `entry` pochodzi ze zmiennej `VITE_RADAR_REMOTE_ENTRY`. Domyślnie to `http://localhost:5001/remoteEntry.js`, w Dockerze trafia przez `ARG`. Adres remote nie jest zaszyty w kodzie, więc ten sam host można wdrożyć z remote na innym serwerze.
- `type: 'module'` oznacza, że remote jest budowany jako ES module, tak jak całe Vite.
- **`shared: {}`**, czyli celowo nic nie jest współdzielone. W klasycznym MFE (React + React) host i remote dzielą jedną kopię Reacta. Tutaj frameworki są różne: remote nie używa Reacta, a host nie używa Vue. Nie ma czego współdzielić, a każda próba dzielenia `vue` czy `pinia` tylko dokłada negocjację wersji, która może się wysypać. Remote przynosi własne Vue, Pinię i Leaflet.
- Wtyczka **nie włącza się w Vitest** (`isVitest ? [] : [federation(...)]`). Testy jednostkowe nie mają działać tylko wtedy, gdy na porcie 5001 akurat chodzi drugi serwer. W testach moduł remote jest mockowany (sekcja 8).

### 3.4 Co się dzieje w przeglądarce – krok po kroku

1. Użytkownik otwiera `http://localhost:5173/`. Ładuje się zwykły bundle Reacta. Remote nie jest jeszcze pobrany.
2. React renderuje `RadarPage`, a w nim `VueRadarHost`. Jego `useEffect` wywołuje `loadRadarRemote()`.
3. `loadRadarRemote()` robi `import('transit_remote_vue/mountRadarMap')`. Wtyczka zamienia to na pobranie `remoteEntry.js` z portu 5001, wywołanie `init()` (inicjalizacja share scope, który tu jest pusty) i `get('./mountRadarMap')`.
4. `get` dociąga chunki JS remote z `http://localhost:5001/assets/...`, a w nich Vue, Pinię, Leaflet i komponent mapy.
5. Host dostaje moduł z funkcją `mountRadarMap` i wywołuje ją na swoim `<div>`.
6. Vue tworzy własną aplikację w tym `<div>`. Leaflet rysuje kafelki OSM, a vue-query pyta API o `/api/ztm/viewport` z tokenem od hosta.

Dzięki temu remote jest **leniwie ładowany**. Użytkownik, który wchodzi tylko na stronę logowania, w ogóle go nie pobiera.

### 3.5 Wymóg „vite build && vite preview”

Remote ma skrypt `serve:remote` w `transit-remote-vue/package.json`:

```json
"serve:remote": "vite build && vite preview"
```

Uruchamia go Playwright (sekcja 8.3), a w Dockerze to samo robi `vite build` plus nginx (sekcja 9). Lokalnie wystarcza zwykłe `npm run dev`, bo `@module-federation/vite` obsługuje tryb dev.

---

## VI.4 Strona remote (Vue) – jak jest zbudowana

### 4.1 Adapter montujący – `transit-remote-vue/src/mountRadarMap.ts`

To jedyna rzecz, którą remote wystawia na zewnątrz. Jest napisana tak, żeby nie zależała od żadnego frameworka hosta. Przyjmuje zwykły `HTMLElement` i zwykły obiekt, a zwraca obiekt z dwiema funkcjami. Dlatego tak samo działałaby z hostem w Svelte, Angularze albo w czystym JS.

```ts
export function mountRadarMap(container: HTMLElement, initialProps: RadarBridgeProps): RadarMapHandle {
  const style = document.createElement('style');
  style.setAttribute(REMOTE_STYLE_ATTRIBUTE, '');
  style.textContent = `${leafletCss}\n${widgetCss}`;

  const root = document.createElement('div');
  root.className = 'tr-remote-root';
  container.append(style, root);

  const pinia = createPinia();
  const queryClient = new QueryClient({ ... });

  let app: VueApp | null = createApp(RadarMapWidget);
  app.use(pinia);
  app.use(VueQueryPlugin, { queryClient });
  app.use(radarDirectivesPlugin);

  const bridge = useBridgeStore(pinia);
  bridge.apply(initialProps);

  app.mount(root);

  return {
    update(nextProps) { if (app) bridge.apply(nextProps); },
    unmount() { app.unmount(); app = null; queryClient.clear(); root.remove(); style.remove(); },
  };
}
```

Wobec przykładu z treści zadania wprowadziłem cztery zmiany:

| W przykładzie z zadania | U mnie | Dlaczego |
|---|---|---|
| `createApp(RadarMapWidget, { ...initialProps })` | propsy trafiają do **Pinii** przez `bridge.apply()` | Propsy root komponentu podane do `createApp` **nie są reaktywne po zamontowaniu**. Nie da się ich potem zmienić z zewnątrz. Store Pinii jest reaktywny, więc wystarczy wpisać nowe wartości. |
| tylko `unmount()` | `update()` **i** `unmount()` | Bez `update()` host przy każdej zmianie propsów (np. kliknięciu „śledź pojazd”) musiałby odmontować i zamontować mapę od nowa. Leaflet straciłby wtedy pozycję, zoom i otwarte popupy, a kafelki ładowałyby się ponownie. |
| `import 'leaflet/dist/leaflet.css'` | `?inline` + własny `<style>` w kontenerze | Zwykły import CSS w remote ładowanym przez federację nie trafia pewnie do dokumentu hosta, a jeśli trafi, to globalnie. `?inline` daje CSS jako string, który wstrzykuję do kontenera i **usuwam przy `unmount()`**. Po remote nie zostają żadne style. |
| `app.mount(container)` | `app.mount(root)` na osobnym `<div>` | Vue przy montowaniu czyści zawartość elementu, więc zabrałoby wstrzyknięty `<style>`. Osobny korzeń rozdziela style od drzewa Vue. |

Każde wywołanie `mountRadarMap` tworzy **własną** Pinię i **własny** `QueryClient`. Dwie mapy na jednej stronie albo ponowne zamontowanie po wylogowaniu nie dzielą stanu ani cache. `unmount()` czyści cache zapytań i timery `refetchInterval`, więc po odmontowaniu remote nie pyta już API w tle.

Wszystkie klasy CSS remote mają prefiks `tr-` (`tr-shell`, `tr-map`, `tr-status`...), żeby nie zderzały się z Tailwindem hosta.

### 4.2 Mostek stanu – `transit-remote-vue/src/stores/bridgeStore.ts`

Store Pinii trzyma wszystko, co przychodzi od hosta. Komponenty Vue czytają z niego jak z każdego innego store'a i nie wiedzą, że po drugiej stronie jest React.

```ts
function apply(props: RadarBridgeProps) {
  apiBaseUrl.value = props.apiBaseUrl.replace(/\/$/, '');
  jwtToken.value = props.jwtToken;
  isAuthenticated.value = props.isAuthenticated ?? Boolean(props.jwtToken);
  selectedStopId.value = props.selectedStopId ?? null;
  focusedVehicleId.value = props.focusedVehicleId ?? null;
  delayThresholdSeconds.value = props.delayThresholdSeconds ?? DEFAULT_DELAY_THRESHOLD_SECONDS;
  callbacks.value = { onStopSelect: props.onStopSelect, onWatchStop: props.onWatchStop };

  const nextWatched = [...(props.watchedStopIds ?? [])].sort((a, b) => a - b);
  if (!sameNumbers(nextWatched, watchedStopIds.value)) {
    watchedStopIds.value = nextWatched;
  }

  const nextFocus = props.focusTarget ?? null;
  if (nextFocus?.requestId !== focusTarget.value?.requestId) {
    focusTarget.value = nextFocus;
  }
}
```

Najważniejsze decyzje:

- **Porównanie tablic zamiast podmiany.** React przy każdym renderze tworzy nową tablicę `watchedStopIds`. Gdybym ją zawsze podmieniał, Vue uznałoby, że coś się zmieniło, i przerysowało wszystkie przystanki. `sameNumbers` przepuszcza zmianę tylko wtedy, gdy zmieniła się zawartość. `shallowRef` zamiast `ref` sprawia, że Vue nie robi z tablicy głęboko reaktywnego proxy.
- **`focusTarget` z `requestId`.** „Pokaż na mapie” to **polecenie**, a nie stan. Gdy użytkownik dwa razy kliknie ten sam punkt, współrzędne się nie zmieniają, a mapa i tak ma polecieć. `radarStore.focusOn()` w hoście za każdym razem podbija `requestId`, a remote reaguje tylko na nowy `requestId`. Zwykłe porównanie obiektów nie zadziała, bo React za każdym razem przekazuje nowy obiekt.
- **Callbacki w `shallowRef`.** Funkcje z Reacta nie powinny być opakowane w proxy Vue. Remote nie wywołuje ich bezpośrednio, tylko przez `bridge.selectStop()` i `bridge.watchStop()`. Komponenty nie znają więc kształtu propsów hosta.

### 4.3 Komponent mapy – `transit-remote-vue/src/components/RadarMapWidget.vue`

Właściwa mapa używa **czystego Leafleta**, bez wrappera `vue-leaflet`, który przy Vue 3.5 bywa niestabilny. Najważniejsze mechanizmy:

| Mechanizm | Gdzie i jak | Dlaczego |
|---|---|---|
| leniwe ładowanie BBox | `instance.on('moveend zoomend', emitViewport)` → composable `useMapViewport` (debounce 300 ms, zaokrąglenie do 4 miejsc) → `useViewportQuery` | Jedno zapytanie na koniec ruchu mapy zamiast dziesiątek w trakcie przesuwania. Zaokrąglenie sprawia, że mikroprzesunięcia trafiają w ten sam klucz cache vue-query. |
| odcięcie przy zoomie < 14 | `isZoomCutOff` → `enabled: false` w zapytaniu i komunikat `role="alert"` | Przy zoomie 13 i mniejszym w widoku jest kilkaset przystanków. Zapytanie w ogóle nie wychodzi do API, co sprawdza test E2E. |
| śledzenie GPS | `useTrackedVehicleQuery(toRef(bridge, 'focusedVehicleId'))`, odświeżanie co 10 s, `flyTo` przy pierwszej pozycji i `panTo` przy kolejnych | Pojazd wybiera host (kliknięcie w tabeli odjazdów), a remote dostaje tylko `focusedVehicleId` i sam pobiera pozycję. |
| przerysowanie przystanków tylko przy realnej zmianie | `stopsSignature`: string z ID przystanków, obserwowanych, wybranego i flagi zalogowania | Pojazdy odświeżają się co 15 s. Gdyby przystanki rysowały się przy każdym odświeżeniu, otwarty popup by się zamykał. To był prawdziwy błąd, który poprawiłem. |
| popup po przerysowaniu | `openStopId` i `marker.openPopup()` po `clearLayers()` | Gdy przystanek dostaje status „obserwowany”, warstwa się przerysowuje, a popup zostaje otwarty. |
| `ResizeObserver` → `invalidateSize()` | w `onMounted` | Leaflet liczy rozmiar przy tworzeniu. Kontener od hosta dostaje ostateczny rozmiar później (grid, Tailwind), więc bez tego kafelki pokrywały tylko część panelu. Tak było na początku. |
| sprzątanie | `onBeforeUnmount`: `disconnect`, `off()`, `remove()` | Remote będzie montowany i odmontowywany wiele razy, np. przy przejściach między stronami, i nie może zostawiać listenerów. |

Atrybut `data-mfe="transit_remote_vue"` na korzeniu pozwala testom E2E sprawdzić, że na ekranie jest mapa z Vue, a nie zapasowa z Reacta.

### 4.4 Wspólny kontrakt typów

Kontrakt jest opisany dwa razy: `transit-remote-vue/src/bridge/types.ts` (źródło po stronie remote) i `transit-radar-web/src/mfe/radarBridge.ts` (kopia po stronie hosta). Host deklaruje moduł zdalny w `transit-radar-web/src/mfe/remotes.d.ts`:

```ts
declare module 'transit_remote_vue/mountRadarMap' {
  import type { RadarBridgeProps, RadarMapHandle } from './radarBridge';
  export function mountRadarMap(container: HTMLElement, initialProps: RadarBridgeProps): RadarMapHandle;
}
```

Bez tej deklaracji TypeScript nie wie, czym jest `import('transit_remote_vue/mountRadarMap')`, bo takiego pakietu nie ma w `node_modules`. Kopia zamiast importu z drugiego projektu jest świadoma: oba projekty mają być **niezależne**, z osobnym `package.json` i osobnym buildem. W prawdziwym zespole kontrakt trafiłby do małego wspólnego pakietu npm.

### 4.5 Własna dyrektywa i composable w remote

Zadanie wymaga, żeby każdy mikrofrontend był pełnoprawną aplikacją w swojej technologii. Remote ma więc własne:

- **composable** `useMapViewport` (`src/composables/useMapViewport.ts`), czyli odpowiednik hooka `useMapViewport` z hosta, napisany w stylu Vue: `shallowRef`, `computed`, `onScopeDispose` do sprzątania timera,
- **dyrektywę** `v-delay-badge` (`src/directives/vDelayBadge.ts`), czyli odpowiednik Callback Ref z hosta. Koloruje opóźnienie śledzonego pojazdu, gdy przekracza próg. Rejestruje ją plugin `radarDirectivesPlugin`. Próg dostaje od hosta przez `delayThresholdSeconds`, bo host zna ustawienia punktów przesiadkowych.

### 4.6 Tryb samodzielny

`transit-remote-vue/index.html` i `src/main.ts` pozwalają uruchomić remote bez hosta (`npm run dev` w `transit-remote-vue` i wejście na `http://localhost:5001`). `main.ts` wywołuje ten sam `mountRadarMap` z `jwtToken: null` i callbackiem, który wypisuje wybrany przystanek na stronie. Zespół od mapy może pracować i debugować bez uruchamiania Reacta, a to jest jeden z głównych powodów stosowania MFE.

---

## VI.5 Strona hosta (React) – jak się to pisze

### 5.1 Dlaczego nie da się po prostu napisać `<VueMap />`

JSX kompiluje się do `React.createElement(VueMap, props)`, a React oczekuje, że `VueMap` będzie funkcją zwracającą elementy Reacta. Komponent Vue jest obiektem z `setup` i szablonem skompilowanym do funkcji renderującej **wirtualny DOM Vue**. React nie umie go wyrenderować, a Vue nie umie wejść do drzewa Reacta.

Rozwiązanie polega na tym, że React renderuje **pusty `<div>`**, oddaje go Vue i obiecuje, że nie będzie dotykał jego zawartości. Od tej chwili w środku rządzi Vue, a React zarządza tylko tym, kiedy `<div>` istnieje.

Do tego służą dwa narzędzia Reacta:

- **`useRef`** – uchwyt do prawdziwego węzła DOM (`containerRef.current`),
- **`useEffect`** – kod, który działa **po** wstawieniu `<div>` do DOM, z funkcją sprzątającą wywoływaną przy odmontowaniu.

### 5.2 Komponent `VueRadarHost` – `transit-radar-web/src/mfe/VueRadarHost.tsx`

Cały kod z omówieniem:

```tsx
export function VueRadarHost({ fallback, ...hostedProps }: VueRadarHostProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const handleRef = useRef<RadarMapHandle | null>(null);
  const token = useAuthStore((state) => state.token);
  const [status, setStatus] = useState<RemoteStatus>('loading');
```

- `containerRef` to `<div>`, który dostanie Vue.
- `handleRef` przechowuje obiekt `{ update, unmount }` zwrócony przez remote. Jest w refie, a nie w stanie, bo jego zmiana nie powinna powodować renderu.
- Token czytam **tutaj, z Zustand**, a nie przez propsy. Strona `RadarPage` nie musi wiedzieć, że mapa potrzebuje tokena. To szczegół integracji.
- `status` ma trzy wartości: `loading`, `ready` i `failed`. Steruje napisem ładowania i fallbackiem.

```tsx
  const bridgeProps: RadarBridgeProps = {
    ...hostedProps,
    apiBaseUrl: API_BASE_URL,
    jwtToken: token,
    isAuthenticated: Boolean(token),
  };
  const latestPropsRef = useRef(bridgeProps);
  latestPropsRef.current = bridgeProps;
```

Każdy render składa aktualny komplet propsów dla remote. `latestPropsRef` to wzorzec **„latest ref”**. Montowanie jest asynchroniczne, bo trzeba pobrać `remoteEntry.js`, a w tym czasie propsy mogą się zmienić, np. dojdą punkty przesiadkowe z API. Gdyby efekt montujący użył `bridgeProps` z domknięcia, zamontowałby mapę ze **starymi** danymi. Przez ref zawsze bierze najnowsze.

```tsx
  useEffect(() => {
    let isCancelled = false;

    loadRadarRemote()
      .then(({ mountRadarMap }) => {
        if (isCancelled || !containerRef.current) return;
        handleRef.current = mountRadarMap(containerRef.current, latestPropsRef.current);
        setStatus('ready');
      })
      .catch((error: unknown) => {
        if (!isCancelled) {
          console.warn('Nie udało się załadować mikrofrontendu mapy – używam mapy React.', error);
          setStatus('failed');
        }
      });

    return () => {
      isCancelled = true;
      handleRef.current?.unmount();
      handleRef.current = null;
    };
  }, []);
```

To **efekt montujący**. Ma pustą tablicę zależności, więc działa raz na życie komponentu.

- `isCancelled` chroni przed wyścigiem. Gdy użytkownik wyjdzie ze strony, zanim remote się pobierze, Promise rozwiąże się po odmontowaniu i bez flagi zamontowałby Vue w nieistniejącym `<div>`. To samo dotyczy podwójnego wywołania efektu w `StrictMode` w trybie dev.
- Funkcja sprzątająca wywołuje `unmount()` remote. Vue niszczy wtedy aplikację, Leaflet zdejmuje listenery, a vue-query zatrzymuje odświeżanie.
- Przy błędzie (brak sieci albo wyłączony serwer 5001) komponent przechodzi w `failed`.

**To jest główna różnica wobec przykładu z zadania.** Tam efekt ma zależności `[token, focusedVehicleId, onStopSelected]`, więc każda zmiana pojazdu albo nowa referencja callbacku powoduje `unmount` i ponowny `mount` całej mapy Vue. U mnie mapa montuje się **raz**, a zmiany idą drugim efektem:

```tsx
  useEffect(() => {
    handleRef.current?.update(bridgeProps);
  });
```

To **efekt synchronizujący** bez tablicy zależności, więc działa po każdym renderze. Wywołanie jest tanie, bo `bridge.apply()` to kilka przypisań, a tablice i `focusTarget` są porównywane po zawartości (sekcja 4.2). Brak tablicy zależności ma też dodatkowy plus: nie trzeba memoizować callbacków (`useCallback`), bo nieważne, czy referencja `onStopSelect` się zmieniła. Remote i tak dostaje najnowszą.

```tsx
  if (status === 'failed') {
    return <>{fallback}</>;
  }

  return (
    <div className="relative h-full w-full" data-testid="mfe-radar-host" data-mfe-status={status}>
      <div ref={containerRef} className="h-full w-full" />
      {status === 'loading' && (
        <div className="absolute inset-0 ...">Ładowanie mikrofrontendu mapy (Vue)…</div>
      )}
    </div>
  );
}
```

Napis ładowania jest **rodzeństwem** kontenera, a nie dzieckiem. Gdyby był w środku `containerRef`, React i Vue walczyłyby o te same węzły DOM. W kontenerze nie ma żadnych dzieci Reacta, więc należy on w całości do Vue.

### 5.3 Ładowanie remote – `transit-radar-web/src/mfe/loadRadarRemote.ts`

```ts
export const isRadarRemoteEnabled = import.meta.env.VITE_RADAR_REMOTE !== 'off';

let pending: Promise<RadarRemoteModule> | null = null;

export function loadRadarRemote(): Promise<RadarRemoteModule> {
  if (!isRadarRemoteEnabled) {
    return Promise.reject(new Error('Mikrofrontend mapy jest wyłączony (VITE_RADAR_REMOTE=off).'));
  }

  pending ??= import('transit_remote_vue/mountRadarMap').catch((error: unknown) => {
    pending = null;
    throw error;
  });

  return pending;
}
```

- **Jeden Promise na całą aplikację** (`pending ??=`). Gdy użytkownik przejdzie między stronami tam i z powrotem, remote nie jest pobierany ponownie.
- **Reset po błędzie** (`pending = null` w `catch`). Gdy remote był chwilowo niedostępny, następna wizyta na stronie radaru spróbuje znowu, zamiast w kółko zwracać zapamiętany błąd.
- **Wyłącznik** `VITE_RADAR_REMOTE=off` pozwala zbudować hosta bez MFE, a wtedy od razu działa mapa React.
- Osobny plik pozwala testom **zamockować** ładowanie (`vi.mock('./loadRadarRemote')`) bez wtyczki federacji.

### 5.4 Fallback – mapa w React

`RadarPage` przekazuje jako `fallback` pełną mapę napisaną w React (`src/components/map/RadarMap.tsx` z react-leaflet), która powstała w części podstawowej zadania (moduł 5). Dzięki temu:

- część podstawowa (15 pkt za mapę) jest spełniona niezależnie od bonusu,
- awaria serwera remote nie psuje aplikacji, co jest standardową praktyką w MFE: host ma działać, gdy remote leży,
- jest test E2E, który blokuje `remoteEntry.js` i sprawdza, że mapa React działa (sekcja 8.3).

### 5.5 Użycie na stronie – `transit-radar-web/src/pages/RadarPage.tsx`

```tsx
<VueRadarHost
  watchedStopIds={[...watchedStopIds]}
  selectedStopId={selectedStop?.stopId ?? null}
  focusedVehicleId={trackedVehicle?.vehicleId ?? null}
  focusTarget={focusTarget}
  delayThresholdSeconds={alertThresholdSeconds}
  onStopSelect={selectStop}
  onWatchStop={handleWatchStop}
  fallback={<RadarMap ... />}
/>
```

Ze strony to wygląda jak zwykły komponent Reacta. Cała złożoność integracji siedzi w `VueRadarHost`. Skąd biorą się dane:

| Prop | Źródło w hoście | Co robi remote |
|---|---|---|
| `watchedStopIds` | punkty przesiadkowe z TanStack Query (`useZtmWatchpoints`) | rysuje te przystanki na czerwono, a w popupie zamiast „Obserwuj” pokazuje status |
| `selectedStopId` | `radarStore.selectedStop` (Zustand) | powiększa i podświetla wybrany przystanek |
| `focusedVehicleId` | `radarStore.trackedVehicle`, ustawiany kliknięciem kursu w tabeli odjazdów | pobiera pozycję GPS co 10 s, leci do pojazdu i pokazuje kartę z prędkością i kierunkiem |
| `focusTarget` | `radarStore.focusOn()` z przycisku „Pokaż na mapie” w karcie punktu | `flyTo` na współrzędne |
| `delayThresholdSeconds` | najmniejszy próg z punktów użytkownika | dyrektywa `v-delay-badge` koloruje opóźnienie |
| `onStopSelect` | `radarStore.selectStop` | wywołuje po kliknięciu „Odjazdy” w popupie, a host ładuje tablicę odjazdów w panelu bocznym |
| `onWatchStop` | `createMutation.mutate(...)` | wywołuje po kliknięciu „Obserwuj”, a host tworzy punkt przez API i odświeża listę, która wraca do remote jako nowe `watchedStopIds` |

Ostatni wiersz pokazuje pełny cykl. Remote zgłasza zdarzenie, host wykonuje mutację, TanStack Query unieważnia cache, lista się odświeża, a nowe propsy trafiają do remote przez `update()`. **Jedno źródło prawdy** (lista punktów w hoście) i przepływ w jedną stronę, tak jak w zwykłym React.

---

## VI.6 Komunikacja między frameworkami – dlaczego propsy i callbacki

Zadanie podaje trzy możliwości: callbacki, obiekt subskrypcji albo szynę zdarzeń `window.dispatchEvent(new CustomEvent(...))`. Wybrałem **propsy w dół i callbacki w górę**, opakowane w `update()`:

| Kryterium | propsy + callbacki (wybrane) | szyna `CustomEvent` na `window` |
|---|---|---|
| typowanie | pełne, jeden interfejs `RadarBridgeProps` | `detail: any`, nazwy zdarzeń jako stringi |
| zasięg | lokalny dla jednej instancji mapy | globalny, więc dwie mapy słyszałyby swoje zdarzenia |
| stan początkowy | jest od razu w `mountRadarMap(container, props)` | remote, który załaduje się później, przegapia wcześniejsze zdarzenia |
| sprzątanie | znika razem z `unmount()` | trzeba pamiętać o `removeEventListener` po obu stronach |
| testowanie | wystarczy wywołać funkcję z obiektem | trzeba symulować zdarzenia globalne |

Szyna zdarzeń ma sens, gdy wiele niezależnych remote musi rozmawiać ze sobą bez wiedzy hosta. Przy jednym hoście i jednym remote jawny kontrakt jest prostszy i bezpieczniejszy.

**Token JWT.** Remote nie loguje użytkownika i nie zapisuje tokena. Dostaje go od hosta i dokleja jako `Authorization: Bearer` w swoim `apiFetch` (`transit-remote-vue/src/api/apiFetch.ts`). Po wylogowaniu host przekazuje `jwtToken: null`, a `isAuthenticated: false` ukrywa w popupach przycisk „Obserwuj”. Sesją zarządza jedno miejsce, czyli `authStore` z `persist` w hoście.

**Adres API.** Też przychodzi od hosta (`apiBaseUrl`). Remote nie ma zaszytego adresu, więc działa z API na 7081 lokalnie i na 5081 w Dockerze bez przebudowy.

---

## VI.7 CORS – trzy miejsca

Strona ma origin `http://localhost:5173`, a pobiera zasoby z dwóch innych originów:

1. **Remote → przeglądarka hosta.** `remoteEntry.js` i chunki z `:5001` ładowane jako moduły ES wymagają nagłówka `Access-Control-Allow-Origin`. W dev i preview zapewnia go `cors: true` w `transit-remote-vue/vite.config.ts`, a w Dockerze `transit-remote-vue/nginx.conf`:
   ```nginx
   add_header Access-Control-Allow-Origin * always;
   location = /remoteEntry.js { add_header Cache-Control "no-cache"; ... }
   location /assets/ { add_header Cache-Control "public, immutable"; expires 1y; ... }
   ```
   `remoteEntry.js` ma `no-cache`, bo to manifest, który po nowym wdrożeniu remote musi wskazać nowe chunki. Chunki w `/assets/` mają hash w nazwie, więc można je cache'ować na rok. Zespół remote może więc wdrożyć nową wersję mapy **bez przebudowy hosta**, a host przy następnym wejściu pobierze nowy manifest. Na tym polega niezależne wdrażanie.
2. **Kod remote → API.** Zapytania wysyła kod Vue, ale działa on na stronie hosta, więc origin to dalej `5173`. Backend musi więc dopuszczać `5173`. Ma też `5001` w `appsettings.json` na potrzeby trybu samodzielnego remote.
3. **Host → API.** Zwykłe CORS z części podstawowej.

---

## VI.8 Testy

Zadanie wymaga, żeby każdy mikrofrontend miał **własne testy w swojej technologii**.

### 8.1 Remote – Vitest + Vue Test Utils (12 testów)

```bash
cd transit-remote-vue && npm test
```

| Plik | Co sprawdza |
|---|---|
| `src/mountRadarMap.spec.ts` | adapter: montuje aplikację w kontenerze ze `<style>` jako pierwszym dzieckiem, `update()` zmienia token i listę **w tym samym** elemencie (bez ponownego montowania), po `unmount()` kontener jest pusty, a późniejsze `update()` niczego nie psuje |
| `src/stores/bridgeStore.spec.ts` | `apply()`: normalizacja adresu API, brak podmiany listy obserwowanych przy tej samej zawartości, przekazywanie zdarzeń mapy do callbacków hosta |
| `src/composables/useMapViewport.spec.ts` | odcięcie przy zoomie < 14, zaokrąglenie BBox, debounce, anulowanie timera przy zniszczeniu scope |
| `src/directives/vDelayBadge.spec.ts` | klasy alertu przy przekroczonym progu, sprzątanie przy odmontowaniu |

W Vitest wtyczka federacji jest wyłączona, a testy importują `mountRadarMap` bezpośrednio, jak zwykły moduł.

### 8.2 Host – Vitest + Testing Library (`src/mfe/VueRadarHost.spec.tsx`)

```bash
cd transit-radar-web && npx vitest run src/mfe
```

Moduł remote jest zamockowany (`vi.mock('./loadRadarRemote')`), więc testy sprawdzają **zachowanie hosta**, a nie Vue:

1. montowanie na prawdziwym `HTMLDivElement` z tokenem odczytanym z Zustand,
2. zmiana propsa wywołuje `update()`, a **nie** ponowne `mount` (`toHaveBeenCalledTimes(1)`). Odmontowanie hosta wywołuje `unmount()` remote,
3. błąd ładowania `remoteEntry.js` pokazuje fallback.

### 8.3 End-to-end – Playwright z Page Object Model

`transit-radar-web/playwright.config.ts` uruchamia **trzy** serwery: remote przez `npm run serve:remote` (czyli `vite build && vite preview` na 5001), API na 5181 i hosta na 5174. W `e2e/radar.spec.ts` dwa testy dotyczą MFE:

- test radaru sprawdza `data-mfe="transit_remote_vue"`, czyli że na ekranie jest mapa Vue, a potem BBox w zapytaniu, odcięcie przy zoomie i brak zapytań poniżej zoomu 14. Testuje więc remote **w środku prawdziwego hosta**,
- test fallbacku blokuje `remoteEntry.js` (`radar.blockRadarRemote()` w POM) i sprawdza, że jest mapa bez `data-mfe` z działającymi przystankami.

---

## VI.9 Docker

`docker-compose.yml` ma trzy kontenery. Remote jest osobnym kontenerem, co przy MFE jest naturalne, bo każda aplikacja wdraża się sama:

| Serwis | Obraz | Port | Uwagi |
|---|---|---|---|
| `api` | `aspnet:8.0` | 5081 → 8080 | dopuszcza CORS dla `http://localhost:5173` |
| `remote` | `node:22-alpine` → `nginx:1.27-alpine` | 5001 → 80 | `vite build`, nagłówki CORS i cache w `nginx.conf` |
| `web` | `node:22-alpine` → `nginx:1.27-alpine` | 5173 → 80 | `ARG VITE_API_URL` i `ARG VITE_RADAR_REMOTE_ENTRY` wbudowywane w czasie buildu |

Adres remote w hoście jest ustalany **w czasie buildu** (`ARG`), bo Vite zamienia `import.meta.env.*` na stałe. Trzeba podać adres, pod którym **przeglądarka** widzi remote (`http://localhost:5001/remoteEntry.js`), a nie nazwę serwisu w sieci Dockera (`http://remote`). Kod federacji wykonuje się w przeglądarce użytkownika, a nie w kontenerze.

Sprawdzone: wszystkie trzy obrazy budują się z `docker compose up --build`, `remoteEntry.js` zwraca 200 z `Access-Control-Allow-Origin: *`, a z originu 5173 przechodzą rejestracja, logowanie i viewport.

---

## VI.10 Jak napisać to od zera – kolejność kroków

Kolejność, w której warto to robić, żeby na każdym etapie coś działało:

1. **Remote jako zwykła aplikacja Vue.** `npm create vite@latest transit-remote-vue -- --template vue-ts`, potem Pinia, `@tanstack/vue-query` i Leaflet. Napisz `RadarMapWidget.vue` i uruchom go samodzielnie.
2. **Adapter montujący.** Napisz `mountRadarMap(container, props)` zwracające `{ update, unmount }`. Przepisz `main.ts`, żeby sam korzystał z adaptera. Jeśli tryb samodzielny działa przez adapter, będzie działał też w hoście.
3. **Store mostka.** Przenieś wszystko, co przychodzi z zewnątrz, do jednego store'a Pinii z metodą `apply(props)`. Komponenty czytają tylko z niego.
4. **CSS.** Zamień globalne importy CSS na `?inline` i wstrzykuj je do kontenera. Dodaj prefiks klas.
5. **Federacja w remote.** `npm i -D @module-federation/vite`, a w `vite.config.ts` ustaw `name`, `filename: 'remoteEntry.js'` i `exposes`. Sprawdź, że `http://localhost:5001/remoteEntry.js` się otwiera.
6. **Federacja w hoście.** W `vite.config.ts` hosta dodaj `remotes` z tym samym `name` i `entry` ze zmiennej środowiskowej. Dodaj `remotes.d.ts` z deklaracją modułu.
7. **`VueRadarHost`.** `useRef` na `<div>`, `useEffect` z `import()` i sprzątaniem, a do tego drugi `useEffect` z `update()`. Najpierw sam token, potem kolejne propsy.
8. **Callbacki.** Dodaj `onStopSelect` i `onWatchStop` do kontraktu i podłącz je do store'ów i mutacji hosta.
9. **Fallback i obsługa błędów.** Status `failed` i mapa zapasowa.
10. **Testy** po obu stronach i E2E z `serve:remote`.
11. **Docker:** osobny kontener remote z nginx, nagłówki CORS, `ARG` z adresem remote w hoście.

---

## VI.11 Problemy, na które trafiłem, i ich przyczyny

| Objaw | Przyczyna | Naprawa |
|---|---|---|
| Kafelki OSM pokrywają tylko część panelu | Leaflet zmierzył kontener, zanim CSS gridu hosta nadał mu ostateczny rozmiar | `ResizeObserver` → `map.invalidateSize()` |
| Popup przystanku zamyka się co 15 s | odświeżenie pojazdów przerysowywało też warstwę przystanków | rysowanie przystanków tylko przy zmianie `stopsSignature` i ponowne otwarcie popupu |
| Mapa resetuje zoom po kliknięciu „śledź” | (ryzyko w wersji z przykładu zadania) ponowny `mount` przy każdej zmianie propsów | jeden `mount` i `update()` przez Pinię |
| Test remote sprawdzający treść `<style>` dostawał pusty string | w Vitest z `css: false` import `?inline` zwraca pusty CSS | test sprawdza obecność i usunięcie elementu `<style>`, a nie jego treść |
| Testy Vitest hosta zależałyby od serwera 5001 | wtyczka federacji próbowałaby rozwiązać `transit_remote_vue` | wtyczka wyłączona przy `VITEST` i mock `loadRadarRemote` |
| `npm ci` w Dockerze: `Missing: @emnapi/core` | lockfile z macOS bez wpisów zależności opcjonalnego pakietu wasm Vite 8 | lockfile naprawiony w kontenerze Linux (opis w części V, rozdział V.11) |

---

## VI.12 Pytania, które mogą paść przy oddawaniu

**Czym MFE różni się od zwykłego lazy loadingu (`React.lazy`)?**
`React.lazy` dzieli **jeden** build na chunki. Wszystko jest kompilowane razem, w jednej wersji zależności i jednym frameworku. Przy MFE remote to **osobny projekt** z własnym `package.json`, buildem i wdrożeniem, a host nie zna jego kodu w czasie budowania, tylko adres `remoteEntry.js`.

**Dlaczego `shared` jest puste?**
Bo host i remote nie mają wspólnego frameworka. Współdzielenie ma sens dla bibliotek obecnych po obu stronach (np. React w hoście i w remote React), żeby nie ładować ich dwa razy i mieć jedną instancję kontekstu. Tutaj każda strona ma swój framework.

**Co się stanie, gdy remote padnie?**
`import()` zwróci błąd, `VueRadarHost` przejdzie w `failed` i pokaże mapę React. Sprawdza to test E2E. Przy następnej wizycie na stronie radaru host spróbuje ponownie, bo `loadRadarRemote` czyści zapamiętany Promise po błędzie.

**Jak Vue dowiaduje się o zmianie tokena po zalogowaniu?**
`VueRadarHost` subskrybuje `authStore`, a nowy token wywołuje render. Efekt synchronizujący woła wtedy `update()`, `bridge.apply()` zapisuje token w Pinii, a kolejne zapytania `apiFetch` dostają nowy nagłówek.

**Dlaczego remote sam pyta API, zamiast dostawać dane od hosta?**
Bo mapa jest jego domeną: to remote wie, jaki jest BBox, zoom i kiedy odciąć zapytania. Gdyby dane dostarczał host, musiałby znać szczegóły działania mapy i oba zespoły byłyby od siebie zależne. Host przekazuje tylko to, co jest jego, czyli sesję, wybory użytkownika i punkty przesiadkowe.

**Dlaczego drugi `useEffect` nie ma tablicy zależności?**
Bo ma przekazać **komplet** aktualnych propsów po każdym renderze. Lista zależności musiałaby wymieniać wszystkie pola i wymagałaby memoizacji callbacków. Koszt wywołania jest pomijalny, a deduplikację robi `apply()` po stronie Vue.

**Czy dałoby się to zrobić z innym frameworkiem zamiast Vue?**
Tak. Host zna tylko funkcję `mountRadarMap(container, props) → { update, unmount }`. Remote w Svelte 5 wystawiłby taką samą funkcję (`mount(Component, { target, props })`), a `VueRadarHost` nie zmieniłby się poza nazwą modułu.

---

## VI.13 Mapa plików

| Plik | Rola |
|---|---|
| `transit-remote-vue/vite.config.ts` | federacja: `exposes ./mountRadarMap`, port 5001, CORS |
| `transit-remote-vue/src/mountRadarMap.ts` | adapter `mount` / `update` / `unmount`, izolacja CSS |
| `transit-remote-vue/src/stores/bridgeStore.ts` | Pinia: stan od hosta i callbacki |
| `transit-remote-vue/src/bridge/types.ts` | kontrakt `RadarBridgeProps` / `RadarMapHandle` |
| `transit-remote-vue/src/components/RadarMapWidget.vue` | mapa Leaflet: BBox, zoom cutoff, pojazdy, śledzenie |
| `transit-remote-vue/src/composables/useMapViewport.ts` | composable BBox i odcięcia zoomu |
| `transit-remote-vue/src/composables/useZtmQueries.ts` | zapytania vue-query (viewport, pojazd) |
| `transit-remote-vue/src/api/apiFetch.ts` | fetch z tokenem z mostka |
| `transit-remote-vue/src/directives/vDelayBadge.ts` | dyrektywa `v-delay-badge` |
| `transit-remote-vue/src/main.ts`, `index.html` | tryb samodzielny |
| `transit-remote-vue/nginx.conf`, `Dockerfile` | kontener remote |
| `transit-radar-web/vite.config.ts` | federacja: `remotes`, `shared: {}`, wyłączenie w Vitest |
| `transit-radar-web/src/mfe/VueRadarHost.tsx` | most React → Vue (`useRef` + `useEffect`) |
| `transit-radar-web/src/mfe/loadRadarRemote.ts` | jednorazowe ładowanie, reset po błędzie, wyłącznik |
| `transit-radar-web/src/mfe/radarBridge.ts` | kopia kontraktu po stronie hosta |
| `transit-radar-web/src/mfe/remotes.d.ts` | deklaracja modułu zdalnego dla TypeScript |
| `transit-radar-web/src/pages/RadarPage.tsx` | użycie `VueRadarHost` z fallbackiem `RadarMap` |
| `transit-radar-web/src/stores/radarStore.ts` | `focusOn` z `requestId` |
| `transit-radar-web/src/mfe/VueRadarHost.spec.tsx` | testy hosta z mockiem remote |
| `transit-radar-web/e2e/radar.spec.ts`, `e2e/pages/RadarPage.ts` | E2E: mapa Vue w hoście i fallback |
| `transit-radar-web/playwright.config.ts` | uruchamia remote przez `serve:remote` |
| `docker-compose.yml` | trzy kontenery: api, remote, web |

---

# CZĘŚĆ VII. OBRONA – PYTANIA I ODPOWIEDZI

Pytania o mikrofrontendy są w części VI, §12. Tu jest reszta projektu.

## VII.1 Backend

**Dlaczego Domain nie ma żadnych pakietów?**
Żeby reguły biznesowe nie zależały od frameworka. Zmiana EF Core na MongoDB albo ASP.NET na coś innego nie dotyka Domain. Pilnuje tego kompilator, bo `TransitRadar.Domain.csproj` nie ma referencji ani pakietów.

**Gdzie jest walidacja i dlaczego tam?**
Reguły domenowe, takie jak zakres współrzędnych, próg czy format loginu, siedzą w konstruktorach obiektów wartości, więc niepoprawny obiekt w ogóle nie powstanie. Reguły przypadku użycia, takie jak długość hasła czy unikalność loginu, siedzą w handlerze komendy. Kontroler nie waliduje niczego.

**Czym różni się Command od Query?**
Command zmienia stan, np. tworzy użytkownika, i zwraca najwyżej wynik operacji. Query tylko czyta i nie ma efektów ubocznych. Każde ma osobną klasę i osobny handler, a kontroler wysyła je przez `ISender.Send`.

**Po co MediatR, skoro można wstrzyknąć serwis?**
Kontroler nie zależy od konkretnych klas logiki, tylko od jednego `ISender`. Każdy przypadek użycia to osobny, mały handler zamiast rosnącego serwisu. Łatwo dodać zachowania przekrojowe (pipeline behaviors) i testować handlery osobno.

**Jak kod HTTP zależy od wyjątku?**
Jeden `ApiExceptionHandler` (`IExceptionHandler`) mapuje typy wyjątków na 400, 404, 409 i 503. Handler rzuca na przykład `ConflictException`, a nie wie nic o kodzie 409.

**Dlaczego przy złym loginie i złym haśle jest ten sam komunikat?**
Żeby nie zdradzać, czy dany login istnieje (*user enumeration*).

**Co jest w tokenie i czy da się go odczytać bez klucza?**
`sub`, `unique_name`, `exp`, `iss`, `aud`, `jti`, `iat`. Tak, payload to tylko Base64URL. Klucz jest potrzebny do **podpisania** i **zweryfikowania**, a nie do odczytu. Dlatego w tokenie nie ma żadnych sekretów.

**Co się stanie, gdy ktoś zmieni `sub` w tokenie na cudze Id?**
Zmieni się treść, więc podpis HMAC przestanie pasować i middleware zwróci 401. Sprawdza to test z podrobionym podpisem.

**Skąd kontroler wie, kto jest zalogowany?**
Middleware JwtBearer po weryfikacji tokena tworzy `ClaimsPrincipal`. `User.GetUserId()` (`Api/Extensions/ClaimsPrincipalExtensions.cs`) czyta claim `sub`. `UserId` nigdy nie przychodzi w body od klienta.

**Dlaczego cudzy punkt daje 404, a nie 403?**
Żeby nie potwierdzać, że punkt o takim Id istnieje.

**Jak działa cache i co się dzieje przy awarii ZTM?**
Najpierw RAM (`IMemoryCache`): przystanki 24 h, GPS 15 s, odjazdy 15 s. Przystanki mają drugi poziom w postaci pliku. Gdy ZTM nie odpowiada, a plik istnieje, używana jest nawet przeterminowana kopia. Gdy nie działa GPS, viewport zwraca przystanki z `isVehicleDataAvailable = false`. Przy wielu równoległych żądaniach `SemaphoreSlim` przepuszcza do ZTM tylko jedno.

**Jak zapisane są obiekty wartości w SQLite?**
`UserName` i `DelayThreshold` przez `HasConversion` (jedna kolumna), `GeoCoordinates` przez `ComplexProperty` (kolumny `Lat` i `Lon`), a `FilteredLines` jako tekst `"6,12"` z `ValueComparer`.

**Dlaczego współrzędne punktu bierze się ze słownika ZTM, a nie od klienta?**
Klient mógłby podać dowolne współrzędne. Serwer zna prawdziwe położenie słupka. Dane od klienta są używane tylko wtedy, gdy ZTM jest niedostępny.

**Po co `public partial class Program`?**
Przy top-level statements klasa `Program` jest generowana jako wewnętrzna. Deklaracja `partial public` pozwala testom użyć `WebApplicationFactory<Program>`.

## VII.2 Frontend

**Gdzie jest multikomponent i jak się komunikuje?**
`WatchpointBoard` (rodzic) ze stanem `editingId`, `busyId` i `errorById`, a pod nim `WatchpointCard` i `WatchpointEditForm` (potomkowie). Dane idą propsami w dół, a zdarzenia callbackami w górę (`onEdit`, `onDelete`, `onSubmit`, `onCancel`). Rodzic wstawia do karty `children`: tabelę albo formularz.

**Czym różni się Zustand od TanStack Query w tym projekcie?**
Zustand trzyma stan **klienta**: token, wybrany przystanek, śledzony pojazd. TanStack Query trzyma kopię stanu **serwera** z cache, odświeżaniem, statusem ładowania i błędu.

**Jak token trafia do żądań?**
`apiFetch` czyta go przez `useAuthStore.getState().token` i dokleja `Authorization: Bearer`. Komponenty nie widzą nagłówków.

**Co się dzieje po 401?**
`apiFetch` wywołuje `logout()`, stan i `localStorage` są czyszczone, a `RequireAuth` przekierowuje na `/login`.

**Jak lista punktów odświeża się po dodaniu?**
`useMutation` ma `onSuccess: invalidateQueries({ queryKey: ['watchpoints'] })`, więc zapytanie z tym prefiksem pobiera dane od nowa.

**Jak działa leniwe ładowanie mapy?**
`moveend` i `zoomend` → `toViewportBBox` (zaokrąglenie do 4 miejsc) → `useMapViewport` (debounce 300 ms) → BBox w `queryKey` → `GET /api/ztm/viewport` tylko dla widocznego prostokąta. `keepPreviousData` zapobiega migotaniu.

**Jak działa Zoom Cutoff i dlaczego flaga nie czeka na debounce?**
`isZoomCutOff = zoom < 14`, a `enabled` zapytania jest wtedy `false`. Flaga ustawia się od razu, żeby znaczniki zniknęły i komunikat pojawił się natychmiast. Po 300 ms nie wyjdzie już żadne zapytanie.

**Co to jest callback ref z cleanupem i co tu robi?**
Funkcja przekazana jako `ref`, którą React wywołuje z węzłem DOM. Od React 19 może zwrócić funkcję sprzątającą. `useDelayHighlightRef` dodaje wierszowi `<tr>` czerwone klasy, gdy opóźnienie przekracza próg, a cleanup je zdejmuje przy zmianie progu albo usunięciu wiersza.

**Dlaczego `useCallback` w `useDelayHighlightRef`?**
Bez niego każdy render dawałby nową funkcję ref, a React za każdym razem uruchamiałby cleanup i ref od nowa. Z `useCallback` dzieje się to tylko przy zmianie opóźnienia albo progu.

**Jak działa sortowanie i filtrowanie tabeli?**
TanStack Table liczy model wierszy: `getSortedRowModel` po kliknięciu nagłówka (opóźnienie domyślnie malejąco, `sortDescFirst`) i `getFilteredRowModel` z `globalFilterFn` dla pola tekstowego. HTML i Tailwind są napisane w komponencie.

**Dlaczego w `main.tsx` nie ma ponawiania dla 4xx?**
Błędy 400, 401, 403 i 404 nie są przejściowe. Ponowienie dałoby ten sam wynik i tylko opóźniło komunikat.

## VII.3 Testy

**Jak testy integracyjne działają bez internetu?**
`TransitRadarApiFactory` podmienia `IZtmDataProvider` na `FakeZtmDataProvider`, bazę na osobny plik SQLite, a klucz JWT ustawia przez `UseSetting`.

**Co sprawdza test hooka `useMapViewport`?**
`isZoomCutOff(13) === true` i `isZoomCutOff(14) === false`, zaokrąglanie BBox, aktualizację po debounce (fałszywe timery), łączenie szybkich ruchów i natychmiastowe odcięcie.

**Dlaczego w klasie POM nie ma `expect`?**
POM opisuje, **jak** obsłużyć stronę, a test opisuje, **co** ma być prawdą. Asercje w POM mieszałyby te role i utrudniały ponowne użycie metod.

**Co sprawdza E2E?**
Pięć scenariuszy:

1. rejestracja, logowanie, dodanie przystanku 2019 i widoczna tabela odjazdów,
2. duplikat daje komunikat 409,
3. `/my-watchpoints` bez logowania przekierowuje na logowanie,
4. mapa Vue z BBox, odcięciem i brakiem zapytań poniżej zoomu 14,
5. fallback na mapę React po zablokowaniu `remoteEntry.js`.

## VII.4 Docker i środowisko

**Dlaczego nie ma kontenera bazy?**
SQLite to plik, który leży w wolumenie `transitradar-data` kontenera API. Zadanie wymaga osobnego kontenera tylko dla MongoDB i PostgreSQL.

**Dlaczego adres API dla frontendu to `localhost:5081`, a nie `http://api:8080`?**
Kod frontendu wykonuje się w przeglądarce użytkownika, a nie w sieci Dockera. Przeglądarka nie zna nazwy `api`, widzi tylko porty wystawione na hosta.

**Gdzie jest klucz JWT w Dockerze?**
W pliku `.env` (`JWT_KEY`, w `.gitignore`). Compose przekazuje go jako `JwtAuthentication__Key` i odmawia startu bez niego.

## VII.5 Ściąga – gdzie pokazać co w kodzie

| Prowadzący prosi o… | Otwórz |
|---|---|
| obiekty wartości | `TransitRadar.Domain/ValueObjects/*.cs` |
| komendę i handler | `TransitRadar.Application/Auth/Commands/RegisterUserCommand.cs` |
| zapytanie z alertami | `TransitRadar.Application/Watchpoints/Queries/GetUserWatchpointsWithLiveDelaysQuery.cs` |
| cienki kontroler | `TransitRadar.Api/Controllers/WatchpointsController.cs` |
| JWT, CORS, Swagger, potok | `TransitRadar.Api/Program.cs` |
| generowanie tokena | `TransitRadar.Infrastructure/Security/AuthServices.cs` |
| mapowanie VO w EF | `TransitRadar.Infrastructure/Persistence/Configurations/WatchpointConfiguration.cs` |
| cache ZTM | `TransitRadar.Infrastructure/Ztm/CachedZtmDataProvider.cs` |
| obsługę błędów | `TransitRadar.Api/ExceptionHandling/ApiExceptionHandler.cs` |
| test 401/200 | `TransitRadar.Tests/AuthAndWatchpointsApiTests.cs` |
| Zustand + persist | `transit-radar-web/src/stores/authStore.ts` |
| apiFetch + 401 | `transit-radar-web/src/api/apiClient.ts` |
| useQuery / useMutation | `transit-radar-web/src/hooks/useZtmWatchpoints.ts` |
| multikomponent | `transit-radar-web/src/components/watchpoints/WatchpointBoard.tsx` |
| routing | `transit-radar-web/src/App.tsx` |
| BBox + debounce + cutoff | `transit-radar-web/src/hooks/useMapViewport.ts` |
| callback ref | `transit-radar-web/src/hooks/useDelayHighlightRef.ts` |
| TanStack Table | `transit-radar-web/src/components/departures/DeparturesTable.tsx` |
| śledzenie pojazdu | `transit-radar-web/src/components/map/TrackedVehicleLayer.tsx` |
| POM i E2E | `transit-radar-web/e2e/pages/RadarPage.ts`, `e2e/radar.spec.ts` |
| mikrofrontend (host) | `transit-radar-web/src/mfe/VueRadarHost.tsx` |
| mikrofrontend (remote) | `transit-remote-vue/src/mountRadarMap.ts`, `src/stores/bridgeStore.ts` |
| Docker | `docker-compose.yml` |

## VII.6 Polecenia do pokazania na żywo

```bash
dotnet test
```

```bash
cd transit-radar-web && npm test
```

```bash
cd transit-remote-vue && npm test
```

```bash
cd transit-radar-web && npm run test:e2e
```

```bash
docker compose up --build
```

Demo w przeglądarce:

1. `https://localhost:7081/swagger`: Authorize i `GET /api/watchpoints`.
2. `http://localhost:5173`: rejestracja i logowanie.
3. Mapa: oddal ją do zoomu poniżej 14 i pokaż komunikat oraz brak zapytań w zakładce Network.
4. Klik w przystanek, „Obserwuj”.
5. Tabela odjazdów: sortowanie i filtr.
6. Klik w kurs uruchamia śledzenie pojazdu.
7. Wyłącz serwer na porcie 5001 i odśwież. Pokaże się mapa zapasowa w React.
