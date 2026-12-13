# Projekt 4 – ustalenia projektowe

Dokument zbiera decyzje podjęte przed implementacją. Kod powstaje dopiero po jego zatwierdzeniu.

## 1. Zakres i punktacja

| Zadanie | Element | Pkt | Gdzie w systemie |
|---|---|---|---|
| Z0 | problem sync/async + rozwiązanie | 3% | Z2: `mode=blocking` vs `mode=parallel` |
| Z0 | emiter zdarzeń | 3% | `WorkerPool extends EventEmitter` |
| Z0 | event aggregator | 3% | `EventBus` (publish/subscribe, typowany `AppEvent`) |
| Z0 | WebSocket | 3–5% | `/ws`, `WebSocketBroadcaster` subskrybuje `EventBus` |
| Z0 | osobne wątki | 3% | własna pula `worker_threads` w Z2 |
| Z1 | API CRUD w Fastify + TS | 5% | moduł `books` |
| Z1 | OpenAPI/Swagger UI + Postman | 2% | `/docs`, `docs/postman/` |
| Z2 | zliczanie słów i zdań | 10% | moduł `word-count` |
| Z3 | OData | 5% | serwis `odata/` (.NET 10) |
| **Razem** | | **~37–39%** | |

Odpuszczone: Blazor (Z4) w całości, klaster procesów, osobny drugi punkt WebSocket (duplikat w treści).

## 2. Technologie

- **Serwer:** Node 25, TypeScript uruchamiany natywnie (type stripping, `node src/main.ts`), ESM, `tsconfig` z `erasableSyntaxOnly` (bez `enum` i parameter properties; zamiast `enum` unie stringów). JS tylko tam, gdzie nie da się inaczej.
- **Fastify 5**, walidacja i schematy przez **Zod 4** + `fastify-type-provider-zod`, dokumentacja `@fastify/swagger` + `@fastify/swagger-ui` pod `/docs`, WebSocket przez `@fastify/websocket`.
- **Logi:** wbudowany pino, `pino-pretty` w dev.
- **Testy:** brak testów automatycznych (niewymagane); testowanie API przez `pm.test` w Postmanie (wymóg Z1).
- **Jakość:** ESLint (typescript-eslint strict) + Prettier; w C# analizatory i `.editorconfig`.
- **OData:** .NET 10, `Microsoft.AspNetCore.OData`.
- **Bez:** Dockera, gita, kontenera DI, Blazora, testów jednostkowych.

## 3. Konwencje

- Kod po angielsku; logi, komunikaty API, README i dokumentacja po polsku.
- Każda klasa ma jedną odpowiedzialność. SOLID, KISS, YAGNI.
- Bez komentarzy w kodzie (również JSDoc i XML doc); intencję wyrażają nazwy i struktura.
- Zależności przez konstruktor, składane ręcznie w jednym composition root (`buildApp(config)`), dzięki czemu kod pozostaje testowalny, gdyby testy jednak były potrzebne.

## 4. Struktura repozytorium

```
proj4/
├── README.md                 instrukcja uruchomienia + scenariusz demo
├── DESIGN.md
├── docs/postman/             kolekcja + environment
├── server/
│   ├── package.json, tsconfig.json, eslint.config.ts, .env.example
│   ├── scripts/
│   │   ├── generate-corpus.ts      pliki tekstowe do Z2
│   │   └── seed-books.ts           przykładowe książki
│   ├── src/
│   │   ├── main.ts                 start serwera
│   │   ├── app.ts                  buildApp(config) – composition root
│   │   ├── config/app-config.ts    odczyt i walidacja env
│   │   ├── shared/
│   │   │   ├── concurrency/        KeyedMutex (blokada per klucz)
│   │   │   ├── events/             AppEvent, EventBus, EmitterEventBus
│   │   │   ├── http/               error handler (Problem Details), health route
│   │   │   └── websocket/          WebSocketBroadcaster, trasa /ws
│   │   └── modules/
│   │       ├── books/
│   │       │   ├── domain/         Book, błędy domenowe, BookRepository (interfejs)
│   │       │   ├── application/    LibraryService
│   │       │   ├── infrastructure/ FileBookRepository, BookRecord + mapper
│   │       │   └── http/           schematy Zod, trasy
│   │       └── word-count/
│   │           ├── domain/         calculateTextStatistics, TextStatistics
│   │           ├── application/    WordCountService, TextAnalysisExecutor i FileFinder (interfejsy),
│   │           │                   FileCountResult, formatWordCountReport, WordCountJobLogger
│   │           ├── infrastructure/ GlobFileFinder, WorkerPool, text-analysis.worker.ts,
│   │           │                   BlockingExecutor, WorkerPoolExecutor, logWorkerPoolActivity
│   │           └── http/           schematy Zod, trasy
└── odata/
    ├── Domain/Book.cs
    ├── Infrastructure/IBookReader.cs, FileBookReader.cs
    ├── Api/BooksController.cs
    ├── Program.cs
    └── appsettings.json            BooksDirectory
```

## 5. Konfiguracja (`server/.env`, `node --env-file`)

| Zmienna | Znaczenie | Domyślnie |
|---|---|---|
| `PORT` | port HTTP | `3000` |
| `BOOKS_DIR` | katalog plików książek | `./data/books` |
| `WORKER_POOL_SIZE` | rozmiar puli wątków | liczba rdzeni − 1 |
| `LOG_LEVEL` | poziom logów (`debug` pokazuje zdarzenia puli) | `info` |

Walidowane przy starcie do jednego obiektu `AppConfig`. Serwis OData czyta `BooksDirectory` z `appsettings.json` (ten sam katalog).

## 6. Z1 – moduł `books`

### Domena (port biblioteki z Lab1)

| Lab1 | Projekt 4 |
|---|---|
| `Ksiazka` | `Book` (agregat) |
| `#id` (licznik) | `id` – UUID (`crypto.randomUUID`) |
| walidacja autora/tytułu | `InvalidBookError` |
| `#normalizuj` | normalizacja słów kluczowych w `Book` (trim, lowercase, spacje → `-`) |
| `ma_slowo` | `Book.hasKeyword` |
| `Biblioteka.wypozycz/zwroc` | `Book.borrow(reader)` / `Book.return()` (`BookAlreadyBorrowedError`, `BookNotBorrowedError`) |
| `kto_wypozyczyl` | `Book.borrowedBy` |
| `szukaj` | `BookRepository.findByKeyword` |
| `Biblioteka` (koordynacja) | `LibraryService` (warstwa aplikacji) |
| historia wypożyczeń | pominięta (YAGNI) |

Wartości domyślne: `price = 0`, `publisher = "unknown"`, `keywords = []`, `borrowedBy = null`.

### Persystencja

- Jeden plik na książkę: `{BOOKS_DIR}/{uuid}.json` z polami `{ id, author, title, price, publisher, keywords, borrowedBy }`.
- `BookRecord ⇄ Book` w osobnym mapperze; domena nie zna formatu pliku.
- Wszystkie operacje przez `fs.promises`. Zapis atomowy: plik tymczasowy + `rename`.
- Współbieżne zmiany tej samej książki: `LibraryService` wykonuje update, delete, borrow i return pod blokadą per id (`KeyedMutex`, łańcuch Promise w `Map<id, Promise>`). Operacje na tej samej książce idą po kolei, na różnych równolegle. Odczyty nie czekają, bo `rename` jest atomowy. Blokada działa w obrębie jednego procesu, a to wystarcza: Node to jeden proces, OData tylko czyta.

### API

| Metoda | Ścieżka | Opis | Kody |
|---|---|---|---|
| GET | `/books?keyword=` | lista / wyszukiwanie | 200 |
| GET | `/books/:id` | szczegóły | 200, 404 |
| POST | `/books` | utworzenie | 201, 400 |
| PUT | `/books/:id` | pełna zamiana pól edytowalnych (bez `borrowedBy`) | 200, 400, 404 |
| DELETE | `/books/:id` | usunięcie | 204, 404 |
| POST | `/books/:id/borrow` `{ reader }` | wypożyczenie | 200, 404, 409 |
| POST | `/books/:id/return` | zwrot | 200, 404, 409 |

### Walidacja i błędy

- Zod na granicy HTTP (kształt danych, `price ≥ 0`, typy); domena pilnuje invariantów niezależnie od HTTP.
- Jeden `setErrorHandler` mapuje błędy na `application/problem+json`: `InvalidBookError` → 400, `BookNotFoundError` → 404, `BookAlreadyBorrowedError` / `BookNotBorrowedError` → 409, błąd walidacji Zod → 400.

## 7. Z2 – moduł `word-count`

### API

`GET /word-count?directory=...&pattern=...&mode=parallel|blocking` → `text/plain`

```
a.txt - 1520 słów - 87 zdań
b/c.txt - 310 słów - 22 zdań
```

Ścieżki względem podanego katalogu, posortowane alfabetycznie. Nieistniejący katalog → 400. Domyślnie `mode=parallel`.

### Przepływ

1. `WordCountService` przez `FileFinder` (`GlobFileFinder`, `fs.promises.glob`, rekurencja wynika ze wzorca, np. `**/*.txt`) znajduje pliki.
2. Publikuje `wordcount.started` na `EventBus`.
3. Przekazuje każdy plik do `TextAnalysisExecutor` (Strategy):
   - `WorkerPoolExecutor`: zadanie = jeden plik; worker sam czyta plik (`fs.promises`) i liczy przez `calculateTextStatistics`;
   - `BlockingExecutor`: `readFileSync` + liczenie w głównym wątku (demonstracja problemu).
4. Po każdym pliku publikuje `wordcount.fileProcessed`, a gdy pliku nie da się przetworzyć, `wordcount.fileFailed`. Błąd jednego pliku nie przerywa zlecenia: w raporcie pojawia się wiersz `plik - błąd: nie udało się przetworzyć pliku`, a techniczna przyczyna jest tylko w zdarzeniu i logu WARN. Na końcu zawsze publikuje `wordcount.finished` (z `failedCount`).
5. `formatWordCountReport` składa tekstowy spis.

### `WorkerPool` (własna implementacja)

- N stałych workerów (`WORKER_POOL_SIZE`), kolejka FIFO zadań, `run(task): Promise<result>`.
- `extends EventEmitter`: `taskStarted`, `taskFinished` (z `threadId`).
- Udostępnia liczbę aktywnych wątków i rozmiar puli dla logów.
- Zamykana w hooku `onClose` (`worker.terminate()`).
- Słuchacz emitera: `logWorkerPoolActivity` (poziom `debug`).

### Definicje (`calculateTextStatistics`)

- **Słowo:** ciąg liter/cyfr Unicode (`\p{L}`, `\p{N}`).
- Kalkulator i formatter to czyste funkcje, a nie klasy: nie mają stanu ani zależności.
- **Zdanie:** kończy się na `.`, `!`, `?`, `…` (kilka pod rząd = jeden koniec); kropka między cyframi (`3.14`, `12.05.2024`) nie kończy zdania; niepusty tekst bez znaku końca = 1 zdanie.
- Skróty (`np.`, `itp.`) nieobsługiwane – ograniczenie opisane w README.

### Logi (subskrybent `WordCountJobLogger`)

```
[job 7f3a] START  dir=/data/corpus pattern=**/*.txt files=24 | wątki: aktywne 3/7
[job 7f3a] plik a.txt → wątek #4 (412 ms)
[job 7f3a] END    24 plików w 1830 ms | wątki: aktywne 5/7
```

## 8. Z0 – zdarzenia i WebSocket

### Emitter vs aggregator

- **EventEmitter:** słuchacz zna konkretny obiekt (`workerPool.on('taskFinished', ...)`).
- **Event Aggregator:** `EventBus` = `EventPublisher` (`publish`) + `EventSubscriber` (`subscribe(type, handler)`) + `AllEventsSubscriber` (`subscribeAll(handler)`), typowany unią `AppEvent`. Serwisy dostają tylko `EventPublisher`, subskrybenci tylko interfejs do subskrypcji. Nadawcy i odbiorcy znają tylko bus. Implementacja `EmitterEventBus` używa wewnętrznie `EventEmitter`.

### Zdarzenia `AppEvent`

| Typ | Nadawca |
|---|---|
| `book.created`, `book.updated`, `book.deleted`, `book.borrowed`, `book.returned` | `LibraryService` |
| `wordcount.started`, `wordcount.fileProcessed`, `wordcount.fileFailed`, `wordcount.finished` | `WordCountService` |

Subskrybenci: `WebSocketBroadcaster` (wszystkie), `WordCountJobLogger` (`wordcount.*`).

### WebSocket

- `/ws`, kierunek serwer → klient, wiadomości `{ type, payload, occurredAt }`.
- Demonstracja klientem WS w Postmanie.

### Sync vs async

1. `GET /word-count?mode=blocking` na dużym korpusie, a w tym czasie `GET /health` → wisi do końca zlecenia (zablokowany event loop).
2. To samo z `mode=parallel` → `/health` odpowiada natychmiast, a logi pokazują pracę wielu wątków.

## 9. Z3 – OData (`odata/`, .NET 10)

- Jeden projekt, podział na foldery: `Domain`, `Infrastructure`, `Api`.
- `FileBookReader : IBookReader` asynchronicznie czyta `*.json` z `BooksDirectory`.
- `BooksController : ODataController` z `[EnableQuery]`, tylko odczyt: `GET /odata/Books`, `GET /odata/Books({id})`.
- Pola: `Id, Author, Title, Price, Publisher, Keywords, BorrowedBy`.
- Opcje: `$filter`, `$orderby`, `$select`, `$top`, `$skip`, `$count`.
- Demonstracja requestami w Postmanie.

## 10. Testy

Testy automatyczne nie są wymagane w zadaniach, więc na razie ich nie piszemy. Jedyne wymagane testowanie to `pm.test` w kolekcji Postmana (sekcja 11). Gdyby testy wróciły, kandydaci to `Book` i `calculateTextStatistics` (Vitest).

## 11. Postman (`docs/postman/`)

- Kolekcja: CRUD, borrow/return, search, word-count (oba tryby), OData, WebSocket.
- Environment z `baseUrl`, `odataUrl` i `corpusDir`.
- WebSocket nie mieści się w formacie kolekcji v2.1, więc jest opisany w README (New → WebSocket w Postmanie).
- `pm.test` w każdym żądaniu (status, kształt odpowiedzi); `POST /books` zapisuje `bookId` do zmiennej.
- Uruchamiana przez Collection Runner.

## 12. Uruchomienie

```
cd server && npm install && npm run seed && npm run corpus:generate && npm run dev
cd odata && dotnet run
```

Skrypty npm: `dev`, `start`, `typecheck`, `lint`, `seed`, `corpus:generate`.

## 13. Kolejność prac

1. Szkielet serwera: config, `buildApp`, logger, error handler, health, lint.
2. Z1: domena `Book` → `FileBookRepository` → `LibraryService` → trasy + Zod + Swagger.
3. Z0: `EventBus`, `WebSocketBroadcaster`, `/ws`; publikacja zdarzeń z `LibraryService`.
4. Z2: `calculateTextStatistics` → `WorkerPool` + worker → executory → `WordCountService` → logger → trasa.
5. Skrypty `seed-books` i `generate-corpus`.
6. Z3: serwis OData.
7. Kolekcja Postmana.
8. README ze scenariuszem demonstracji (który krok pokazuje który punkt oceny).
