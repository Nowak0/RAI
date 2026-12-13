# Projekt 4 – notatka do obrony

				Dla każdego zadania: co trzeba było zrobić, jak to zrobiliśmy i dlaczego właśnie tak. Instrukcja uruchomienia jest w [§.md](README.md), a pełna lista decyzji w [DESIGN.md](DESIGN.md).

## Spis treści

1. [Zakres i ogólna architektura](#1-zakres-i-ogólna-architektura)
2. [Z1 – API CRUD w Fastify](#2-z1--api-crud-w-fastify)
3. [Z1 – OpenAPI, Swagger UI i Postman](#3-z1--openapi-swagger-ui-i-postman)
4. [Z2 – zliczanie słów i zdań](#4-z2--zliczanie-słów-i-zdań)
5. [Z0 – osobne wątki](#5-z0--osobne-wątki)
6. [Z0 – problem sync/async i jego rozwiązanie](#6-z0--problem-syncasync-i-jego-rozwiązanie)
7. [Z0 – emiter zdarzeń](#7-z0--emiter-zdarzeń)
8. [Z0 – event aggregator](#8-z0--event-aggregator)
9. [Z0 – WebSocket](#9-z0--websocket)
10. [Z3 – OData w .NET](#10-z3--odata-w-net)
11. [Czego nie robiliśmy i dlaczego](#11-czego-nie-robiliśmy-i-dlaczego)
12. [Możliwe pytania na obronie](#12-możliwe-pytania-na-obronie)

---

## 1. Zakres i ogólna architektura

| Zadanie | Element | Punkty |
|---|---|---|
| Z0 | sync/async, emiter, aggregator, WebSocket, wątki | ok. 15–17% |
| Z1 | CRUD w Fastify + TS, Swagger, Postman | 7% |
| Z2 | zliczanie słów i zdań | 10% |
| Z3 | OData | 5% |
| **Razem** | | **ok. 37–39%** |

Projekt składa się z dwóch niezależnych procesów:

```
Postman / przeglądarka
   │                          │
   ▼                          ▼
Node + Fastify (:3000)     .NET OData (:5000)
 Z1, Z2, Z0                 Z3, tylko odczyt
   │                          │
   └──── server/data/books/{uuid}.json ────┘
```

Procesy nie rozmawiają ze sobą. Łączy je wyłącznie wspólny katalog z plikami książek i ich format. Node zapisuje i czyta, .NET tylko czyta.

### Dlaczego taka architektura

- **Jeden serwer Node z modułami.** Moduły `books` i `word-count` żyją w jednym serwerze Fastify, ale każdy ma własne warstwy. Dzięki temu dzielą jeden `EventBus` i jeden WebSocket, więc Z0 da się pokazać na danych z Z1 i Z2, bez sztucznych przykładów.
- **Podział na warstwy w każdym module** (podejście Clean Architecture):
  - `domain`: czysta logika, np. reguły książki albo definicja słowa i zdania. Nie zależy od niczego.
  - `application`: serwisy, które koordynują pracę i zależą tylko od interfejsów (`BookRepository`, `FileFinder`, `TextAnalysisExecutor`, `EventPublisher`).
  - `infrastructure`: implementacje tych interfejsów (pliki, wątki, glob).
  - `http`: trasy Fastify i schematy Zod, czyli tłumaczenie HTTP na wywołania serwisów.
- **Composition root.** Wszystkie obiekty powstają ręcznie w jednym miejscu, w `buildApp(config)` w `server/src/app.ts`. Zależności trafiają do klas przez konstruktor. Kontener DI byłby przesadą przy tej skali (YAGNI), a ręczne składanie widać w kodzie czarno na białym.
- **TypeScript uruchamiany natywnie.** Node 25 sam usuwa typy z plików `.ts` (type stripping), więc nie ma kroku kompilacji. Wymusza to `erasableSyntaxOnly`: zamiast `enum` używamy unii stringów (`"parallel" | "blocking"`), a pola klas zapisujemy jawnie, bez skrótu w konstruktorze.

---

## 2. Z1 – API CRUD w Fastify

### Co trzeba było zrobić

- API CRUD w Fastify, oparte na bibliotece z Lab1.
- Każda książka zapisana jako osobny plik JSON, nazwany numerem książki, w konfigurowalnym katalogu.
- Operacje na plikach asynchroniczne, na Promise'ach.
- TypeScript (wymagany do pełnej punktacji).

### Jak to zrobiliśmy

**Port biblioteki z Lab1.** Klasy `Ksiazka` i `Biblioteka` przenieśliśmy do TS, rozdzielając odpowiedzialności:

| Lab1 | Projekt 4 | Plik |
|---|---|---|
| `Ksiazka` | `Book` (agregat domenowy) | `modules/books/domain/book.ts` |
| licznik `#id` | UUID (`crypto.randomUUID`) | jw. |
| wyjątek przy braku autora/tytułu | `InvalidBookError` | `domain/book-errors.ts` |
| `#normalizuj` | `normalizeKeyword` (trim, małe litery, spacje → `-`) | `domain/book.ts` |
| `ma_slowo` | `Book.hasKeyword` | jw. |
| `wypozycz` / `zwroc` | `Book.borrow(reader)` / `Book.return()` | jw. |
| `szukaj` | `BookRepository.findByKeyword` | `domain/book-repository.ts` |
| `Biblioteka` | `LibraryService` | `application/library-service.ts` |

Reguły wypożyczania są teraz w samej książce. `borrow` rzuca `BookAlreadyBorrowedError`, gdy książka jest już wypożyczona, a `return` rzuca `BookNotBorrowedError`, gdy nie jest. Wartości domyślne: `price = 0`, `publisher = "unknown"`, `keywords = []`.

**Zapis do plików** (`infrastructure/file-book-repository.ts`):

- Ścieżka pliku to `{BOOKS_DIR}/{uuid}.json`, a katalog ustawia zmienna `BOOKS_DIR` w `.env`.
- Wszystkie operacje idą przez `fs/promises`: `readFile`, `writeFile`, `readdir`, `rename`, `unlink`.
- Zapis jest atomowy. Najpierw zapisujemy plik tymczasowy, potem `rename` podmienia go na docelowy. Czytelnik nigdy nie zobaczy w połowie zapisanego pliku.
- `BookRecord` to format pliku sprawdzany schematem Zod przy odczycie. Osobny mapper zamienia `BookRecord` na `Book` i z powrotem, więc domena nie wie, jak wygląda plik.

**Współbieżność** (`shared/concurrency/keyed-mutex.ts`):

- Każda zmiana książki to sekwencja: odczyt pliku → `await` → zmiana → zapis → `await`. Node ma jeden wątek, ale między `await` mogą się wcisnąć inne żądania. Bez ochrony pięć równoległych `borrow` odczytałoby `borrowedBy: null` i wszystkie by przeszły, a `PUT` mógłby nadpisać świeże wypożyczenie starym stanem.
- Dlatego `LibraryService` wykonuje update, delete, borrow i return przez `KeyedMutex.runExclusive(id, …)`. Każde id ma swój łańcuch Promise w `Map`: kolejna operacja na tej samej książce czeka na poprzednią, a operacje na różnych książkach idą równolegle. Gdy łańcuch się opróżni, wpis znika z mapy.
- Efekt: z pięciu równoległych `borrow` dokładnie jeden dostaje 200, reszta 409. `PUT` równolegle z `borrow` zachowuje obie zmiany. `borrow` równolegle z `DELETE` dostaje 404 i nie „wskrzesza” pliku.
- Odczyty nie są blokowane, bo dzięki `rename` zawsze widzą cały plik.

**API:**

| Metoda | Ścieżka | Kody |
|---|---|---|
| GET | `/books?keyword=` | 200 |
| GET | `/books/:id` | 200, 404 |
| POST | `/books` | 201 + `Location`, 400 |
| PUT | `/books/:id` | 200, 400, 404 |
| DELETE | `/books/:id` | 204, 404 |
| POST | `/books/:id/borrow` | 200, 404, 409 |
| POST | `/books/:id/return` | 200, 404, 409 |

**Walidacja i błędy:**

- Zod na granicy HTTP sprawdza kształt danych, np. że `price` jest liczbą ≥ 0, a `id` to poprawny UUID.
- `Book` niezależnie pilnuje własnych reguł. Gdyby ktoś wywołał domenę z pominięciem HTTP (np. skrypt `seed`), reguły dalej obowiązują.
- Wszystkie błędy aplikacji dziedziczą po `ApplicationError` i mają kategorię: `invalid-input`, `not-found` albo `conflict`.
- Jeden handler (`shared/http/error-handling.ts`) zamienia kategorię na kod HTTP 400/404/409 i odsyła odpowiedź w standardzie Problem Details (`application/problem+json`, RFC 9457).

### Dlaczego tak

- **UUID zamiast licznika.** Licznik z Lab1 żył w pamięci i po restarcie serwera zaczynałby od nowa, nadpisując pliki. Szukanie największego numeru w katalogu przy każdym dodaniu byłoby wolne i podatne na wyścig dwóch żądań. UUID jest unikalny bez żadnej koordynacji.
- **Reguły w `Book`, a nie w serwisie.** Książka sama wie, czy można ją wypożyczyć. Serwis tylko pobiera, wywołuje metodę i zapisuje. Tak wygląda agregat w DDD i tak zachowujemy SRP.
- **Domena nie zna HTTP.** Błąd domenowy mówi tylko „konflikt”, a dopiero handler HTTP decyduje, że to kod 409. Gdyby doszło inne API, domena się nie zmienia.
- **Fastify zamiast Express.** Wymagał tego temat zadania. Do tego Fastify ma wbudowaną walidację schematów, szybki logger pino i ekosystem wtyczek (Swagger, WebSocket).
- **Zod zamiast ręcznych `if`-ów.** Jeden schemat daje walidację, typy TS i dokumentację OpenAPI jednocześnie.
- **Brak historii wypożyczeń.** Lab1 ją miał, ale zadanie jej nie wymaga (YAGNI).

---

## 3. Z1 – OpenAPI, Swagger UI i Postman

### Co trzeba było zrobić

Udokumentować API w OpenAPI z interfejsem Swagger UI oraz pokazać i przetestować API w Postmanie.

### Jak to zrobiliśmy

- **Swagger.** `@fastify/swagger` buduje specyfikację OpenAPI z tych samych schematów Zod, które walidują żądania. Pośredniczy w tym `fastify-type-provider-zod`. `@fastify/swagger-ui` wystawia interfejs pod `http://localhost:3000/docs`, a surowy JSON jest pod `/docs/json`.
- **Postman.** W `docs/postman/` leży kolekcja i environment.
  - Foldery: System, Z1, Z2, Z3.
  - Folder Z1 przechodzi pełny cykl życia książki: dodanie, lista, wyszukanie, szczegóły, edycja, wypożyczenie, konflikt, zwrot, ponowny zwrot, błędy walidacji, usunięcie i 404.
  - Każde żądanie ma testy `pm.test`: status, nagłówek `Content-Type` i kształt odpowiedzi.
  - `POST /books` zapisuje `bookId` do zmiennej, a kolejne żądania z niej korzystają.
  - Całość uruchamia się w Collection Runner.

### Dlaczego tak

- **Dokumentacja z kodu.** Schematy są w jednym miejscu, więc dokumentacja nie może się rozjechać z faktycznym zachowaniem API.
- **Testy w Postmanie zamiast jednostkowych.** Zadanie wymaga testowania w Postmanie, a testy jednostkowe nie są punktowane. Kod jest jednak przygotowany pod testy: zależności idą przez konstruktor, a domena to czyste klasy i funkcje.

---

## 4. Z2 – zliczanie słów i zdań

### Co trzeba było zrobić

- Serwer dostaje katalog i wzorzec nazw plików.
- Dla każdego pasującego pliku liczy słowa i zdania.
- Zwraca listę tekstową w formacie `nazwa pliku - liczba słów - liczba zdań`.
- Operacje na plikach są asynchroniczne.
- Logi pokazują start i koniec zlecenia oraz liczbę wątków, żeby było widać współbieżność.

### Jak to zrobiliśmy

**Endpoint:** `GET /word-count?directory=...&pattern=**/*.txt&mode=parallel|blocking`, odpowiedź `text/plain`:

```
rozdzial-1/tekst-01.txt - 675547 słów - 61982 zdań
wstep.txt - 6 słów - 3 zdań
```

**Przepływ** (`application/word-count-service.ts`):

1. `GlobFileFinder` sprawdza, czy katalog istnieje (jeśli nie, zwraca 400), i szuka plików wbudowanym `fs.promises.glob`. Ścieżki są względne i posortowane.
2. Serwis publikuje zdarzenie `wordcount.started`.
3. Każdy plik trafia do wybranego **executora**, czyli implementacji interfejsu `TextAnalysisExecutor` (wzorzec Strategy):
   - `WorkerPoolExecutor` zleca plik puli wątków (opis w sekcji 5);
   - `BlockingExecutor` czyta plik `readFileSync` i liczy w głównym wątku (opis w sekcji 6).
4. Po każdym pliku serwis publikuje `wordcount.fileProcessed`. Jeśli pliku nie da się przeczytać (np. brak uprawnień), łapie błąd tylko tego pliku, publikuje `wordcount.fileFailed`, a w raporcie zostaje wiersz `b.txt - błąd: nie udało się przetworzyć pliku`. Komunikat dla klienta jest po polsku i nie zdradza ścieżek na serwerze, a techniczna przyczyna (np. `EACCES: permission denied`) trafia do logu. Pozostałe pliki liczą się normalnie i na końcu zawsze pada `wordcount.finished`, więc log END jest zawsze.
5. `formatWordCountReport` składa wynik w tekst.

**Definicje** (`domain/text-statistics.ts`, funkcja `calculateTextStatistics`):

- **Słowo** to ciąg liter lub cyfr Unicode (`[\p{L}\p{N}]+`). Polskie znaki działają, a interpunkcja nie jest liczona jako słowo.
- **Zdanie:**
  - Kończy się na `.`, `!`, `?` lub `…`, a kilka takich znaków pod rząd (`?!`, `...`) liczy się jako jeden koniec.
  - Kropka między cyframi (`3.14`, `12.05.2024`) nie kończy zdania.
  - Tekst bez znaku końca to jedno zdanie.
  - Technicznie: usuwamy kropki między cyframi, tniemy tekst po znakach końca i liczymy kawałki, które zawierają choć jedną literę lub cyfrę.
- **Znane ograniczenie:** skróty (`np.`, `ok.`) liczą się jako koniec zdania. Opisuje to README.

**Logi** pisze `WordCountJobLogger`, który subskrybuje zdarzenia `wordcount.*`:

```
[job 77593e75] START  tryb=parallel dir=… pattern=**/*.txt files=25 | wątki zajęte: 0/11
[job 77593e75] plik rozdzial-1/tekst-01.txt → wątek #2 (113 ms) | wątki zajęte: 11/11
[job 77593e75] END    25 plików w 296 ms | wątki zajęte: 0/11
```

Gdy któryś plik się nie uda, pojawia się linia `WARN … plik b.txt → błąd: …`, a END ma dopisek `(błędy: 1)`.

**Korpus testowy.** `npm run corpus:generate` tworzy 24 pliki po ok. 4 MB w trzech podkatalogach, plus krótki `wstep.txt` (`Krótki wstęp. Sprawdzamy czy działa. pozdrawiam.`, łatwo policzyć ręcznie i porównać z wynikiem) i `notatka.md` (na nim widać, że wzorzec `*.txt` go pomija).

### Dlaczego tak

- **Synchroniczna odpowiedź i zdarzenia na boku.** Klient dostaje gotową listę w jednej odpowiedzi, tak jak chce zadanie. Postęp jest dodatkowo widoczny w logach i przez WebSocket. Nie przechowujemy zleceń ani nie robimy odpytywania o status, bo zadanie tego nie wymaga.
- **Błąd pliku jako wynik, nie wyjątek.** Wcześniej `Promise.all` przerywał się na pierwszym błędzie: klient dostawał 500, nie było logu END, a reszta plików liczyła się dalej bez sensu. Teraz wynik pliku to unia `FileCountResult` (`counted` albo `failed`), więc jeden zły plik nie psuje całego zlecenia.
- **Strategy dla trybu wykonania.** Serwis nie wie, czy liczy w wątkach, czy w głównym wątku. Dostaje mapę `{ parallel, blocking }` i wybiera executor parametrem. Nowy tryb to nowa klasa bez zmiany serwisu (OCP).
- **Kalkulator jako czysta funkcja.** Nie ma stanu ani zależności, więc klasa niczego by nie dodała. Ta sama funkcja działa w workerze i w głównym wątku.
- **`FileFinder` jako interfejs.** Warstwa aplikacji nie zależy od `fs`, tylko od abstrakcji (DIP).
- **Glob z biblioteki standardowej.** Node ma `fs.promises.glob`, więc nie potrzebujemy zewnętrznej paczki. Rekurencja wynika ze wzorca: `*.txt` przeszukuje tylko katalog główny, `**/*.txt` także podkatalogi.

---

## 5. Z0 – osobne wątki

### Co trzeba było zrobić

Wydzielić pracę obciążającą procesor do osobnych wątków (`worker_threads`) albo procesów (`cluster`).

### Jak to zrobiliśmy

Napisaliśmy własną pulę wątków `WorkerPool` (`infrastructure/worker-pool.ts`, ok. 120 linii):

- Przy starcie tworzy N workerów. N to `WORKER_POOL_SIZE`, domyślnie liczba rdzeni − 1.
- `run(task)` zwraca Promise. Zadanie trafia do kolejki FIFO, a pierwszy wolny worker je dostaje. Wolne wątki są brane po kolei (round-robin), więc praca rozkłada się równo.
- Worker odsyła `{ ok: true, result }` albo `{ ok: false, error }`, a pula odpowiednio rozwiązuje lub odrzuca Promise.
- Gdy worker padnie (zdarzenie `error`), jego zadanie zostaje odrzucone, a na jego miejsce powstaje nowy wątek.
- `close()` odrzuca czekające zadania i kończy wątki. Woła go hook `onClose` Fastify, więc nic nie zostaje po zamknięciu serwera.
- Pula jest generyczna (`WorkerPool<TTask, TResult>`) i nie wie nic o tekstach.

Skrypt workera (`text-analysis.worker.ts`) dostaje ścieżkę pliku, **sam czyta plik** przez `fs.promises.readFile`, liczy statystyki i odsyła wynik razem ze swoim `threadId` i czasem pracy.

### Dlaczego tak

- **Pula zamiast nowego wątku na każdy plik.** Uruchomienie wątku kosztuje kilkadziesiąt ms. Stała pula płaci ten koszt raz, przy starcie serwera.
- **Własna pula zamiast biblioteki** (np. piscina). Zadanie ocenia zrozumienie mechanizmu. Własna implementacja to też naturalne miejsce na emiter zdarzeń (sekcja 7).
- **Worker sam czyta plik.** Główny wątek przesyła tylko krótką ścieżkę, a nie kilka MB tekstu. Kopiowanie danych między wątkami też kosztuje.
- **Zadanie = jeden plik.** Plików jest więcej niż wątków, więc wszystkie wątki są zajęte, a kolejka wyrównuje różnice w rozmiarach plików.
- **`worker_threads` zamiast `cluster`.** Cluster dzieli ruch HTTP między procesy, co nie pomaga, gdy jedno żądanie wymaga ciężkich obliczeń. Do równoległego liczenia w ramach jednego żądania właściwym narzędziem są wątki.

---

## 6. Z0 – problem sync/async i jego rozwiązanie

### Co trzeba było zrobić

Pokazać problem wynikający z jednowątkowości Node.js i sposób jego rozwiązania.

### Problem

Node wykonuje JavaScript w jednym wątku z pętlą zdarzeń (event loop). Operacje wejścia/wyjścia (sieć, pliki) oddaje do libuv i w tym czasie obsługuje inne żądania. Kod synchroniczny i obciążający CPU zajmuje jednak jedyny wątek: dopóki się nie skończy, serwer nie obsłuży niczego innego, nawet trywialnego `/health`.

### Jak to pokazaliśmy

Ten sam endpoint ma dwa tryby:

| | `mode=blocking` | `mode=parallel` |
|---|---|---|
| Odczyt pliku | `readFileSync` | `fs.promises.readFile` w workerze |
| Liczenie | główny wątek | wątki z puli |
| Czas zlecenia (ok. 100 MB) | ok. 1,7 s | ok. 0,3 s |
| `GET /health` w trakcie | czeka ok. 1,5 s | ok. 2 ms |

Demonstracja: wysyłamy `word-count` w trybie `blocking` i od razu `/health`. Odpowiedź przychodzi dopiero po zakończeniu zlecenia. W trybie `parallel` `/health` odpowiada natychmiast.

### Rozwiązanie

Dwie rzeczy działają razem:

1. **Asynchroniczne I/O** (`fs.promises`) nie blokuje pętli zdarzeń podczas czytania z dysku.
2. **Wątki robocze** przejmują obliczenia, więc główny wątek tylko rozdziela zadania i składa wyniki.

Samo `async/await` nie wystarczy. Gdyby liczenie odbywało się w głównym wątku, nawet po asynchronicznym odczycie dalej blokowałoby serwer. Dlatego potrzebne są wątki. Dodatkowa korzyść: na wielu rdzeniach całość jest kilka razy szybsza.

### Dlaczego tak

`BlockingExecutor` jest drugą implementacją tego samego interfejsu. Dzięki temu problem i rozwiązanie porównujemy na identycznym kodzie domenowym, a różni się tylko sposób wykonania.

---

## 7. Z0 – emiter zdarzeń

### Co trzeba było zrobić

Wykorzystać emiter zdarzeń (`EventEmitter`).

### Jak to zrobiliśmy

`WorkerPool extends EventEmitter<WorkerPoolEvents>` i emituje:

- `taskStarted(threadId)`, gdy wątek przyjmuje zadanie;
- `taskFinished(threadId)`, gdy je kończy.

Słuchaczem jest funkcja `logWorkerPoolActivity` (`infrastructure/worker-pool-activity-logger.ts`), podpięta w `app.ts`:

```ts
pool.on("taskStarted", (threadId) => logger.debug(`Wątek #${threadId} przyjął zadanie (zajęte …)`));
```

Logi są na poziomie `debug`, żeby nie zaśmiecać zwykłego widoku. Żeby je zobaczyć, uruchom serwer z `LOG_LEVEL=debug`. Mapa zdarzeń jest typowana, więc TypeScript pilnuje nazw zdarzeń i argumentów.

### Dlaczego tak

Emiter pasuje tam, gdzie słuchacz **zna konkretny obiekt** i chce wiedzieć, co się z nim dzieje. Pula wątków to typowy przykład: komponent, który sam informuje o swoim stanie. Tak samo działają obiekty wbudowane w Node, np. `server.on("request")` czy `stream.on("data")`.

---

## 8. Z0 – event aggregator

### Co trzeba było zrobić

Zastosować wzorzec Event Aggregator, czyli centralną szynę zdarzeń.

### Jak to zrobiliśmy

**Interfejsy** (`shared/events/event-bus.ts`):

```ts
interface EventPublisher<E>      { publish(event: E): void }
interface EventSubscriber<E>     { subscribe(type, handler): void }
interface AllEventsSubscriber<E> { subscribeAll(handler): void }
interface EventBus<E> extends EventPublisher<E>, EventSubscriber<E>, AllEventsSubscriber<E> {}
```

**Implementacja** `EmitterEventBus` używa w środku `EventEmitter`. Przy publikacji dopisuje czas zdarzenia (`occurredAt`) i powiadamia słuchaczy danego typu oraz słuchaczy wszystkich zdarzeń.

**Zdarzenia** są typowane unią `AppEvent = BookEvent | WordCountEvent` (`app-events.ts`):

| Nadawca            | Zdarzenia                                                                        |
| ------------------ | -------------------------------------------------------------------------------- |
| `LibraryService`   | `book.created`, `book.updated`, `book.deleted`, `book.borrowed`, `book.returned` |
| `WordCountService` | `wordcount.started`, `wordcount.fileProcessed`, `wordcount.finished`             |

| Odbiorca | Co subskrybuje |
|---|---|
| `WebSocketBroadcaster` | wszystkie zdarzenia (`subscribeAll`) |
| `WordCountJobLogger` | trzy zdarzenia `wordcount.*` |

### Dlaczego tak

- **Różnica wobec emitera.** Przy emiterze słuchacz zna nadawcę, jak przy telefonie do konkretnej osoby. Przy aggregatorze nadawcy i odbiorcy znają tylko szynę, jak przy tablicy ogłoszeń. `LibraryService` nie wie, że istnieje WebSocket albo logger, i nie musi się zmieniać, gdy dojdzie nowy odbiorca (OCP, luźne powiązania).
- **Wąskie interfejsy (ISP).** Serwis dostaje tylko `EventPublisher`, więc niczego nie może subskrybować. Subskrybenci dostają tylko interfejs do subskrypcji.
- **Typowanie.** `subscribe("wordcount.finished", handler)` daje w handlerze dokładny typ ładunku tego zdarzenia. Literówka w nazwie zdarzenia to błąd kompilacji.
- **Implementacja na `EventEmitter`.** Nie ma sensu pisać od zera mechanizmu, który Node już ma. Wartością aggregatora jest centralny punkt i typowany kontrakt, a nie sam mechanizm powiadamiania.

---

## 9. Z0 – WebSocket

### Co trzeba było zrobić

Wykorzystać WebSocket (lub SignalR) do komunikacji z klientem.

### Jak to zrobiliśmy

- `@fastify/websocket` wystawia `ws://localhost:3000/ws`.
- `WebSocketBroadcaster` (`shared/websocket/`) przechowuje zbiór podłączonych klientów i usuwa ich po rozłączeniu. Subskrybuje **wszystkie** zdarzenia z `EventBus` i rozsyła je jako JSON:

```json
{ "type": "book.borrowed", "payload": { "id": "…", "borrowedBy": "Jan Kowalski", … }, "occurredAt": "2026-12-07T21:03:52.064Z" }
```

- Kierunek jest tylko serwer → klient.
- Demonstracja w Postmanie: New → WebSocket → Connect, potem w drugiej karcie wykonujemy żądania z kolekcji. Format kolekcji v2.1 nie obsługuje żądań WebSocket, dlatego instrukcja jest w README.

### Dlaczego tak

- **WebSocket jako zwykły subskrybent szyny.** To ten sam mechanizm co logger, więc dodanie WebSocketu nie zmieniło ani jednej linii w serwisach. Na tym połączeniu Z0 najlepiej widać sens aggregatora.
- **Tylko serwer → klient.** Klient niczego nie wysyła, bo do zmian służy REST. Dwukierunkowy protokół wymagałby własnego formatu komend i walidacji, a zadanie tego nie potrzebuje.
- **WebSocket zamiast odpytywania.** Klient dostaje zdarzenie w chwili, gdy ono zachodzi, bez ciągłych zapytań. Widać na żywo np. postęp zliczania plik po pliku.
- **`BroadcastClient` jako interfejs.** Broadcaster zależy od minimalnego kontraktu (`send`, `readyState`, `on("close")`), a nie od konkretnej klasy z biblioteki `ws`.

---

## 10. Z3 – OData w .NET

### Co trzeba było zrobić

Udostępnić wybrane dane z Z1 w standardzie OData jako osobny endpoint, w JS albo .NET.

### Czym jest OData

Standard (OASIS) zapytań przez URL. Klient sam decyduje, co chce dostać:

- `$filter` filtruje,
- `$orderby` sortuje,
- `$select` wybiera pola,
- `$top` i `$skip` stronicują,
- `$count` dodaje liczbę wyników.

`$metadata` opisuje model danych, więc narzędzia (Excel, Power BI, generatory klientów) potrafią z nim pracować bez dodatkowej dokumentacji.

### Jak to zrobiliśmy

Osobny projekt `odata/` w .NET 10 z pakietem `Microsoft.AspNetCore.OData`, ok. 115 linii:

| Plik | Rola |
|---|---|
| `Domain/Book.cs` | encja tylko do odczytu: `Id, Author, Title, Price, Publisher, Keywords, BorrowedBy` |
| `Infrastructure/IBookReader.cs` | interfejs: wszystkie książki albo jedna po `Id` |
| `Infrastructure/FileBookReader.cs` | asynchronicznie czyta pliki `*.json` z katalogu książek |
| `Api/BooksController.cs` | `ODataController` z `[EnableQuery]` dla listy i dla pojedynczej książki |
| `Program.cs` | model EDM (`EntitySet<Book>("Books")`), rejestracja zależności, trasa `/odata` |
| `appsettings.json` | `BooksDirectory` wskazuje na `../server/data/books` |

`[EnableQuery]` zamienia opcje z URL na zapytanie LINQ wykonywane na `IQueryable<Book>`. Przykład:

```
GET /odata/Books?$filter=Keywords/any(k: k eq 'nobel') and Price gt 40&$select=Title&$orderby=Price desc
```

### Dlaczego tak

- **.NET zamiast JS.** W .NET OData to oficjalna, utrzymywana biblioteka Microsoftu, która robi całą pracę: parsowanie zapytań, model EDM, `$metadata`. W Node nie ma dojrzałego odpowiednika, więc trzeba by ją w dużej części pisać samemu.
- **Tylko odczyt.** Zadanie mówi o *udostępnianiu* danych. Zapis z dwóch procesów do tych samych plików wymagałby synchronizacji i powielenia reguł domenowych (wypożyczanie, normalizacja) w drugim języku. Przy samym odczycie .NET nie może zepsuć danych.
- **Wspólny katalog zamiast wywołań HTTP do Node.** Kontraktem jest format pliku. Serwisy są niezależne: OData działa nawet wtedy, gdy Node jest wyłączony.
- **Ten sam podział warstw co w Node.** Kontroler nie wie, skąd pochodzą dane. Zna tylko `IBookReader`, więc podmiana plików na bazę danych to nowa klasa w `Infrastructure`.
- **Analizatory kodu.** `AnalysisLevel=latest-recommended` i `TreatWarningsAsErrors` sprawiają, że build przechodzi tylko bez ostrzeżeń.

---

## 11. Czego nie robiliśmy i dlaczego

| Pominięte | Powód |
|---|---|
| Z4 Blazor (15–21%) | Największy i najbardziej czasochłonny element. Cel to ok. 35–40%, a reszta zadań go spełnia. |
| `cluster` | Dzieli ruch HTTP między procesy, a w tym projekcie ciężka praca dzieje się w ramach jednego żądania. Wątki pokazują to samo zagadnienie trafniej. |
| Testy jednostkowe | Nie są punktowane, a wymagane testowanie zapewnia Postman. Kod jest na nie gotowy dzięki wstrzykiwaniu zależności. |
| Historia wypożyczeń z Lab1 | Zadanie jej nie wymaga (YAGNI). |
| Docker, git, kontener DI | Niewymagane. Przy tej skali dodałyby złożoność bez korzyści. |

---

## 12. Możliwe pytania na obronie

**Dlaczego Node nie radzi sobie z obliczeniami, skoro jest asynchroniczny?**
Asynchroniczność dotyczy I/O, które Node oddaje do libuv. JavaScript wykonuje się w jednym wątku, więc długie obliczenia go zajmują i event loop stoi. Pokazuje to tryb `blocking`.

**Czym różni się emiter od aggregatora?**
Przy emiterze słuchacz podpina się do konkretnego obiektu (`pool.on(...)`). Przy aggregatorze nadawcy i odbiorcy znają tylko szynę i nie wiedzą o sobie nawzajem.

**Co się stanie, gdy dwa żądania zmienią tę samą książkę jednocześnie?**
Wykonają się po kolei. `LibraryService` trzyma blokadę per id (`KeyedMutex`), więc drugie żądanie czeka, aż pierwsze zapisze plik, i dopiero wtedy go czyta. Dlatego z pięciu równoległych `borrow` przechodzi jedno, a pozostałe dostają 409. Mimo jednego wątku wyścig jest możliwy, bo inne żądania wchodzą między `await`. Blokada działa w jednym procesie i to wystarcza, bo mamy jeden proces Node, a OData tylko czyta. Przy wielu instancjach potrzebne byłoby optimistic locking (pole `version`) albo baza z transakcjami.

**Dlaczego worker sam czyta plik, a nie dostaje tekstu?**
Przesłanie kilku MB między wątkami to kopiowanie danych. Ścieżka ma kilkadziesiąt bajtów, a odczyt i tak jest asynchroniczny.

**Co, jeśli worker się wysypie?**
Pula odrzuca jego zadanie, usuwa martwy wątek i uruchamia nowy, więc zachowuje swój rozmiar. Serwis traktuje to jak błąd tego jednego pliku: w raporcie jest wiersz `plik - błąd: nie udało się przetworzyć pliku`, a reszta zlecenia kończy się normalnie.

**Gdzie jest walidacja?**
W dwóch miejscach z dwóch powodów. Zod na granicy HTTP sprawdza kształt danych i daje czytelne błędy pól. `Book` pilnuje reguł biznesowych niezależnie od tego, kto go wywołuje.

**Gdzie widać SOLID?**
- **SRP:** `FileBookRepository` tylko zapisuje i czyta, `LibraryService` tylko koordynuje, `WordCountJobLogger` tylko loguje.
- **OCP:** nowy executor albo nowy subskrybent szyny nie wymaga zmian w istniejących klasach.
- **LSP:** oba executory są wymienne.
- **ISP:** osobne `EventPublisher` i `EventSubscriber`.
- **DIP:** serwisy zależą od interfejsów, a konkretne klasy składa `buildApp`.

**Jak OData wykonuje `$filter`?**
`[EnableQuery]` parsuje opcje z URL i buduje z nich wyrażenie LINQ (`Where`, `OrderBy`, `Select`, `Skip`, `Take`), które wykonuje się na `IQueryable<Book>` zwróconym przez kontroler.
