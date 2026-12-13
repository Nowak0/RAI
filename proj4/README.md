# Projekt 4 – RAI

Serwer Node.js (Fastify + TypeScript) z biblioteką książek i zliczaniem słów oraz osobny serwis OData w .NET.

| Zadanie | Co jest zrobione | Gdzie |
|---|---|---|
| Z0 | problem sync/async i jego rozwiązanie | `GET /word-count?mode=blocking` vs `mode=parallel` |
| Z0 | emiter zdarzeń | `WorkerPool extends EventEmitter` (`taskStarted`, `taskFinished`) |
| Z0 | event aggregator | `EventBus` / `EmitterEventBus` (publish/subscribe) |
| Z0 | WebSocket | `ws://localhost:3000/ws`, zdarzenia z `EventBus` na żywo |
| Z0 | osobne wątki | własna pula `worker_threads` w Z2 |
| Z1 | CRUD w Fastify + TS, książka = plik JSON | moduł `books`, katalog `BOOKS_DIR` |
| Z1 | OpenAPI / Swagger UI, Postman | `http://localhost:3000/docs`, `docs/postman/` |
| Z2 | zliczanie słów i zdań w plikach | moduł `word-count` |
| Z3 | OData dla danych z Z1 | `odata/` (.NET 10), `http://localhost:5000/odata` |

Szczegóły decyzji projektowych są w [DESIGN.md](DESIGN.md).

## Wymagania

- Node.js 24 lub nowszy (projekt powstał na Node 25). TypeScript uruchamia się natywnie, bez kompilacji.
- .NET SDK 10.
- Postman (kolekcja i WebSocket).

## Uruchomienie

Serwer Node (terminal 1):

```bash
cd server
npm install
npm run seed
npm run corpus:generate
npm run dev
```

Serwis OData (terminal 2):

```bash
cd odata
dotnet run
```

- `npm run seed` dodaje 8 przykładowych książek, jeśli katalog jest pusty.
- `npm run corpus:generate` tworzy w `server/data/corpus` 24 pliki po ok. 4 MB w trzech podkatalogach, a także `wstep.txt` i `notatka.md`. Większy korpus: `npm run corpus:generate -- --files 32 --size-mb 8`.
- Oba serwisy korzystają z tego samego katalogu `server/data/books`. Node zapisuje i odczytuje, OData tylko czyta.

Pozostałe skrypty: `npm start` (bez `--watch`), `npm run typecheck`, `npm run lint`, `npm run format`.

## Konfiguracja

Plik `server/.env` (wzór w `.env.example`):

| Zmienna | Znaczenie | Domyślnie |
|---|---|---|
| `PORT` | port HTTP | `3000` |
| `BOOKS_DIR` | katalog plików książek | `./data/books` |
| `WORKER_POOL_SIZE` | liczba wątków w puli | liczba rdzeni − 1 |
| `LOG_LEVEL` | poziom logów (`debug` pokazuje zdarzenia puli wątków) | `info` |

Serwis OData czyta katalog z `odata/appsettings.json` (`BooksDirectory`).

## API

### Książki (Z1)

| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/books?keyword=` | lista, opcjonalnie wyszukiwanie po słowie kluczowym |
| GET | `/books/:id` | szczegóły |
| POST | `/books` | dodanie (201 + `Location`) |
| PUT | `/books/:id` | zastąpienie danych (bez stanu wypożyczenia) |
| DELETE | `/books/:id` | usunięcie (204) |
| POST | `/books/:id/borrow` | wypożyczenie, body `{ "reader": "..." }` |
| POST | `/books/:id/return` | zwrot |

Każda książka to plik `{BOOKS_DIR}/{uuid}.json`. Zapis jest atomowy: najpierw plik tymczasowy, potem `rename`. Błędy mają format Problem Details (`application/problem+json`). Kody: 400 przy walidacji, 404 gdy książki nie ma, 409 przy ponownym wypożyczeniu lub zwrocie niewypożyczonej książki. Zmiany tej samej książki (PUT, DELETE, borrow, return) wykonują się po kolei dzięki blokadzie per id, więc równoległe wypożyczenia nie przejdą podwójnie.

### Zliczanie słów (Z2)

`GET /word-count?directory=<katalog>&pattern=<glob>&mode=parallel|blocking`

```
rozdzial-1/tekst-01.txt - 675547 słów - 61982 zdań
rozdzial-1/tekst-04.txt - 675540 słów - 61976 zdań
```

- `directory` może być ścieżką bezwzględną albo względną wobec katalogu `server/`.
- `pattern` to glob. `*.txt` przeszukuje tylko katalog główny, `**/*.txt` także podkatalogi. Domyślnie `**/*.txt`.
- `mode=parallel` (domyślny): każdy plik to osobne zadanie w puli `worker_threads`. Worker sam czyta plik przez `fs.promises` i liczy statystyki.
- `mode=blocking`: `readFileSync` i liczenie w głównym wątku. Ten tryb służy wyłącznie do pokazania problemu.
- Słowo to ciąg liter lub cyfr Unicode. Zdanie kończy się na `.`, `!`, `?` lub `…`, a kilka takich znaków pod rząd liczy się jako jeden koniec. Kropka między cyframi (`3.14`, `12.05.2024`) nie kończy zdania. Tekst bez znaku końca liczy się jako jedno zdanie.
- Ograniczenie: skróty (`np.`, `ok.`) są liczone jako koniec zdania.
- Plik, którego nie da się przeczytać, nie przerywa zlecenia. W raporcie dostaje wiersz `plik - błąd: nie udało się przetworzyć pliku`, a techniczna przyczyna (np. `EACCES`) trafia tylko do logu serwera. Pozostałe pliki są liczone normalnie.

### WebSocket (Z0)

`ws://localhost:3000/ws` działa tylko w kierunku serwer → klient. Każde zdarzenie z `EventBus` przychodzi jako:

```json
{ "type": "book.borrowed", "payload": { "id": "…", "title": "Lalka", "borrowedBy": "Jan Kowalski", … }, "occurredAt": "2026-12-07T21:03:52.064Z" }
```

Typy zdarzeń: `book.created`, `book.updated`, `book.deleted`, `book.borrowed`, `book.returned`, `wordcount.started`, `wordcount.fileProcessed`, `wordcount.fileFailed`, `wordcount.finished`.

### OData (Z3)

| Przykład | Co pokazuje |
|---|---|
| `GET /odata/$metadata` | model EDM |
| `GET /odata/Books?$count=true` | lista z licznikiem |
| `GET /odata/Books?$filter=Keywords/any(k: k eq 'nobel') and Price gt 40` | filtr po kolekcji i liczbie |
| `GET /odata/Books?$select=Title,Price&$orderby=Price desc&$top=3&$skip=1` | projekcja, sortowanie, stronicowanie |
| `GET /odata/Books(<uuid>)?$select=Title,Author` | jedna encja po kluczu |

## Scenariusz demonstracji

1. **Z1 Swagger (2%).** Otwórz `http://localhost:3000/docs` i wykonaj `GET /books`.
2. **Z1 Postman (2%).** Zaimportuj `docs/postman/proj4.postman_collection.json` i `proj4.postman_environment.json`, wybierz environment „Projekt 4 – lokalnie” i uruchom kolekcję w Collection Runner. Każde żądanie ma testy `pm.test`. Kolejność w folderze Z1 to pełny cykl: dodanie, wyszukanie, edycja, wypożyczenie, konflikt, zwrot, walidacja, usunięcie i 404.
3. **Z1 pliki (5%).** Po `POST /books` w `server/data/books` pojawia się plik `{id}.json`, a po `DELETE` znika.
4. **Z0 WebSocket i aggregator (6–8%).** W Postmanie: New → WebSocket → `ws://localhost:3000/ws` → Connect. Uruchom folder Z1 albo Z2. W oknie WebSocket na bieżąco pojawiają się zdarzenia `book.*` i `wordcount.*`. `LibraryService` i `WordCountService` publikują je na `EventBus`, nie wiedząc nic o WebSocket ani o logach. `WebSocketBroadcaster` i `WordCountJobLogger` subskrybują bus.
5. **Z2 i wątki (13%).** Wyślij `GET /word-count?directory=data/corpus&pattern=**/*.txt`. W logach serwera widać:
   ```
   [job 77593e75] START  tryb=parallel dir=…/server/data/corpus pattern=**/*.txt files=25 | wątki zajęte: 0/11
   [job 77593e75] plik rozdzial-1/tekst-01.txt → wątek #2 (113 ms) | wątki zajęte: 11/11
   [job 77593e75] plik rozdzial-2/tekst-20.txt → wątek #8 (85 ms) | wątki zajęte: 11/11
   [job 77593e75] END    25 plików w 296 ms | wątki zajęte: 0/11
   ```
   Różne numery wątków i licznik zajętych wątków pokazują, że pliki są przetwarzane równolegle.
6. **Z0 sync/async (3%).** Wyślij `mode=blocking` i od razu `GET /health`. `/health` czeka, aż skończy się całe zlecenie (ok. 1,5 s przy domyślnym korpusie), bo event loop jest zablokowany. Powtórz z `mode=parallel`, a `/health` odpowie w ok. 2 ms. Przy okazji widać też, że tryb równoległy jest szybszy (ok. 0,35 s wobec 1,7 s). Przy większym korpusie różnica rośnie.
7. **Z0 emiter (3%).** Zatrzymaj serwer (`Ctrl+C`) i w katalogu `server` uruchom go z logami `debug` i pulą dwóch wątków:
   ```bash
   LOG_LEVEL=debug WORKER_POOL_SIZE=2 npm start
   ```
   W drugim terminalu wyślij zlecenie dla ośmiu plików:
   ```bash
   curl "http://localhost:3000/word-count?directory=data/corpus&pattern=rozdzial-1/*.txt"
   ```
   W logach serwera pojawiają się wiersze `DEBUG` z emitera i `INFO` z aggregatora:
   ```
   INFO:  [job fed765be] START  tryb=parallel dir=…/server/data/corpus pattern=rozdzial-1/*.txt files=8 | wątki zajęte: 0/2
   DEBUG: Wątek #2 przyjął zadanie (zajęte 1/2)
   DEBUG: Wątek #3 przyjął zadanie (zajęte 2/2)
   DEBUG: Wątek #2 skończył zadanie (zajęte 1/2)
   DEBUG: Wątek #2 przyjął zadanie (zajęte 2/2)
   INFO:  [job fed765be] plik rozdzial-1/tekst-01.txt → wątek #2 (81 ms) | wątki zajęte: 2/2
   ```
   - `DEBUG` wypisuje `logWorkerPoolActivity`, która nasłuchuje bezpośrednio na obiekcie `WorkerPool` (`pool.on("taskStarted", …)`). Słuchacz zna konkretny obiekt nadawcy.
   - `INFO` z `[job …]` wypisuje `WordCountJobLogger`, który zna tylko `EventBus`, a nie nadawcę.
   - Dwa wątki dostają osiem plików, więc widać też kolejkę: wątek po skończeniu zadania od razu bierze następne.

   Zmienne podane w poleceniu mają pierwszeństwo przed `server/.env` i działają tylko dla tego uruchomienia. Na koniec zatrzymaj serwer i wróć do `npm run dev`.
8. **Z3 OData (5%).** Uruchom serwis (`cd odata`, `dotnet run`). Działa, gdy `http://localhost:5000/odata` zwraca JSON z wpisem `Books`. Poniższe adresy wklej do przeglądarki. Wyniki dotyczą ośmiu książek z `npm run seed`.

   | Adres | Oczekiwany wynik |
   |---|---|
   | `http://localhost:5000/odata/$metadata` | XML z opisem encji `Book` |
   | `http://localhost:5000/odata/Books?$count=true` | 8 książek, `"@odata.count": 8` |
   | `http://localhost:5000/odata/Books?$filter=Price gt 40&$select=Title,Price` | Bieguni, Czysty kod, Lalka, Quo vadis |
   | `http://localhost:5000/odata/Books?$filter=Keywords/any(k: k eq 'nobel') and Price gt 40` | Bieguni, Quo vadis |
   | `http://localhost:5000/odata/Books?$select=Title,Price&$orderby=Price desc&$top=3&$skip=1` | Bieguni, Lalka, Quo vadis (najdroższy Czysty kod pominięty) |
   | `http://localhost:5000/odata/Books(<Id>)?$select=Title,Author` | jedna książka, `<Id>` skopiuj z listy |
   | `http://localhost:5000/odata/Books?$filter=Cena gt 40` | błąd 400, bo model nie ma pola `Cena` |

   To samo w terminalu, gdzie `--data-urlencode` koduje spacje i znaki specjalne:
   ```bash
   curl -G http://localhost:5000/odata/Books --data-urlencode '$filter=Price gt 40' --data-urlencode '$select=Title,Price'
   ```
   **Wspólne dane z Z1.** Przy działającym serwerze Node:
   1. Otwórz `http://localhost:5000/odata/Books?$filter=BorrowedBy ne null&$select=Title,BorrowedBy`. Jeśli nic nie jest wypożyczone, `value` to pusta lista.
   2. W Swaggerze (`http://localhost:3000/docs`) wypożycz książkę przez `POST /books/{id}/borrow`.
   3. Odśwież adres z kroku 1. Książka jest na liście, bo OData czyta te same pliki JSON, które zapisuje Node.

   Serwis OData jest tylko do odczytu, więc `POST /odata/Books` zwraca 405.

## Architektura serwera Node

```
server/src/
├── main.ts, app.ts              start i composition root (ręczne składanie zależności)
├── app-events.ts                unia AppEvent = BookEvent | WordCountEvent
├── config/                      walidacja zmiennych środowiskowych (Zod)
├── shared/
│   ├── concurrency/             KeyedMutex, blokada zmian per id
│   ├── events/                  EventBus (interfejsy), EmitterEventBus
│   ├── errors/                  ApplicationError z kategorią błędu
│   ├── http/                    Problem Details, obsługa błędów, /health
│   └── websocket/               WebSocketBroadcaster, /ws
└── modules/
    ├── books/                   domain → application → infrastructure → http
    └── word-count/              domain → application → infrastructure → http
```

- **Warstwy.** Domena (`Book`, `calculateTextStatistics`) nie zależy od niczego. Warstwa aplikacji zależy od interfejsów (`BookRepository`, `FileFinder`, `TextAnalysisExecutor`, `EventPublisher`). Infrastruktura je implementuje. HTTP tylko tłumaczy żądania na wywołania serwisów.
- **Strategy.** `TextAnalysisExecutor` ma dwie implementacje, `WorkerPoolExecutor` i `BlockingExecutor`, wybierane parametrem `mode`.
- **Repository.** `FileBookRepository` z mapperem `BookRecord ⇄ Book`.
- **Walidacja dwupoziomowa.** Zod na granicy HTTP sprawdza kształt danych. `Book` pilnuje własnych reguł, niezależnie od HTTP.

## Architektura serwisu OData

```
odata/
├── Domain/Book.cs                       encja tylko do odczytu
├── Infrastructure/IBookReader.cs        port
├── Infrastructure/FileBookReader.cs     asynchroniczny odczyt plików JSON
├── Api/BooksController.cs               ODataController + [EnableQuery]
└── Program.cs                           model EDM, DI, routing /odata
```
