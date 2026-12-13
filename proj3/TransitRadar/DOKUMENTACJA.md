# TransitRadar – dokumentacja realizacji zadania

Trójmiejski Radar Komunikacyjny ZTM i Spersonalizowany Monitor Przesiadkowy.
Realizacja Aplikacji Internetowych 2026/27, zadanie laboratoryjne 3c.

| | |
|---|---|
| **Wariant** | A – backend **.NET 8** (ASP.NET Core Web API, Clean Architecture, CQRS/MediatR) + frontend **React 19** (Vite, TypeScript) jako host, z mapą w mikrofrontendzie **Vue 3.5 + Pinia** (Module Federation) |
| **IDE** | JetBrains Rider na macOS (całość: solucja `.sln` + projekt frontendu) |
| **Baza danych** | SQLite przez Entity Framework Core 8 (ORM) |
| **Wynik testów** | backend xUnit 32/32 ✅, host Vitest 23/23 ✅, remote Vue Vitest 12/12 ✅, Playwright E2E 5/5 ✅ |
| **Zrealizowane części** | 1–7 w całości (100 pkt), bonusy: śledzenie GPS (+5), Micro-Frontends (+15), Docker (+5) |

Spis treści:

1. [Struktura repozytorium](#1-struktura-repozytorium)
2. [Jak uruchomić projekt](#2-jak-uruchomić-projekt)
3. [Krok 0 – inicjalizacja środowiska i odstępstwa od skryptu](#3-krok-0--inicjalizacja-środowiska)
4. [Część 1 – Bezpieczeństwo, JWT, CORS, Swagger (15 pkt)](#4-część-1--bezpieczeństwo-jwt-cors-swagger-15-pkt)
5. [Część 2 – Clean Architecture, Value Objects, CQRS, DTO, ORM (20 pkt)](#5-część-2--clean-architecture-value-objects-cqrs-dto-orm-20-pkt)
6. [Część 3 – Agregator ZTM, cache, BBox, CRUD (15 pkt)](#6-część-3--agregator-ztm-cache-bbox-crud-15-pkt)
7. [Część 4 – Architektura SPA, routing, stan (15 pkt)](#7-część-4--architektura-spa-routing-stan-15-pkt)
8. [Część 5 – Mapa OSM, leniwe ładowanie BBox, odcięcie zoomu (15 pkt)](#8-część-5--mapa-osm-leniwe-ładowanie-bbox-odcięcie-zoomu-15-pkt)
9. [Część 6 – Hooki, callback ref, tabele, Tailwind (10 pkt)](#9-część-6--hooki-callback-ref-tabele-tailwind-10-pkt)
10. [Część 7 – Testy automatyczne (10 pkt)](#10-część-7--testy-automatyczne-10-pkt)
11. [Część 8 – Rozszerzenia bonusowe (25 pkt)](#11-część-8--rozszerzenia-bonusowe)
12. [Rozbieżności między treścią zadania a rzeczywistym API ZTM](#12-rozbieżności-między-treścią-zadania-a-rzeczywistym-api-ztm)
13. [Kontrakt REST API](#13-kontrakt-rest-api)
14. [Mapa wymagań → pliki (ściąga na odbiór)](#14-mapa-wymagań--pliki)

---

## 1. Struktura repozytorium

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
└── DOKUMENTACJA.md                     ten plik
```

---

## 2. Jak uruchomić projekt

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

## 3. Krok 0 – inicjalizacja środowiska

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

## 4. Część 1 – Bezpieczeństwo, JWT, CORS, Swagger (15 pkt)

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

## 5. Część 2 – Clean Architecture, Value Objects, CQRS, DTO, ORM (20 pkt)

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

## 6. Część 3 – Agregator ZTM, cache, BBox, CRUD (15 pkt)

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

## 7. Część 4 – Architektura SPA, routing, stan (15 pkt)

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

## 8. Część 5 – Mapa OSM, leniwe ładowanie BBox, odcięcie zoomu (15 pkt)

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

## 9. Część 6 – Hooki, callback ref, tabele, Tailwind (10 pkt)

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

## 10. Część 7 – Testy automatyczne (10 pkt)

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

## 11. Część 8 – Rozszerzenia bonusowe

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

## 12. Rozbieżności między treścią zadania a rzeczywistym API ZTM

Wykryte podczas implementacji (21.11.2026). Rozwiązanie jest odporne na obie wersje.

| Zasób z zadania | Stan faktyczny | Obsługa w projekcie |
|---|---|---|
| `https://ckan.multimediagdansk.pl/.../stops.json` (format `{"RRRR-MM-DD": {"stops": [...]}}`) | host **nie odpowiada** (timeout połączenia) | ZTM pyta kolejno: oryginalny URL, potem **`https://ckan2.multimediagdansk.pl/stops?date={date}`** (format płaski `{"lastUpdate", "stops": [...]}`). `ZtmJsonParser.ParseStops` obsługuje **oba formaty** |
| `https://ckan2.multimediagdansk.pl/delays?stopId={id}` (kolekcja `delay`) | zwraca **404** | fallback do **`/departures?stopId={id}`** (kolekcja `departures`, te same pola plus `routeShortName`, `status`). Parser czyta `delay` lub `departures` |
| typy pól | `vehicleCode` raz jest liczbą, raz napisem; `delayInSeconds` bywa `null`; `routeId` to liczba | parser na `JsonElement` z tolerancją typów (liczba lub tekst, `null`) |

Adresy są w `appsettings.json` (`Ztm:StopsUrls`, `Ztm:DeparturesUrls`), więc gdy ZTM przywróci stare endpointy, nic nie trzeba zmieniać. System po prostu użyje pierwszego działającego.

---

## 13. Kontrakt REST API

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

## 14. Mapa wymagań → pliki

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
