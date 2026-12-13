# RAI Lab 1 (JavaScript): notatka do zadań III–VI

| Zadanie | Temat | Waga | Katalog |
|---|---|---|---|
| III | Domknięcia i prototypy | 20% | [3-Prototypy](3-Prototypy) |
| IV | Logika biznesowa i testy | 20% | [4-Biblioteka](4-Biblioteka) |
| V | Konstrukcje języka i Babel | 20% | [4-Biblioteka](4-Biblioteka) (ten sam kod) |
| VI | Bundler (webpack) | 20% | [6-Bundler](6-Bundler) |

Katalog `z3` to zadanie **II** (test „canary”), a nie III. Zadania I i II pominięte.

---

## Zadanie III: testy prototypów i domknięć

### Co trzeba było zrobić

- Kod domenowy i testy w osobnych katalogach, dyrektywa `strict`.
- III.1: konstruktor `Pojazd` z prywatnymi polami (domknięcie), metody `status`, `start(predkosc)`, `stop()`, testy działania i prywatności.
- III.2: ten sam `Pojazd` z metodami w prototypie; testy działania, publiczności pól, `prototype` / `constructor` / `_prototype` oraz zmian prototypu po utworzeniu obiektu.

### Wiedza potrzebna

**Domknięcie (closure).** Funkcja pamięta zmienne z zakresu, w którym powstała, także po zakończeniu funkcji zewnętrznej. Zmienna lokalna konstruktora nie jest właściwością obiektu, więc z zewnątrz nie ma do niej dostępu. Widzą ją tylko funkcje utworzone w tym konstruktorze.

**`new F()`** robi cztery rzeczy:
1. tworzy pusty obiekt,
2. ustawia mu ukryty prototyp `[[Prototype]]` na `F.prototype`,
3. wywołuje `F` z `this` równym temu obiektowi,
4. zwraca ten obiekt (chyba że `F` sama zwróci inny obiekt).

**Łańcuch prototypów.** Gdy właściwości nie ma w obiekcie, silnik szuka jej w prototypie, potem w prototypie prototypu, aż do `null`.

**Trzy podobne nazwy:**

| Nazwa | Co to jest |
|---|---|
| `F.prototype` | zwykła właściwość **funkcji**; stanie się prototypem obiektów tworzonych przez `new F()` |
| `obj.__proto__`, `Object.getPrototypeOf(obj)` | dostęp do ukrytego `[[Prototype]]` **obiektu** |
| `obj._prototype` | nic specjalnego, taka właściwość nie istnieje (`undefined`) |

**`constructor`** to właściwość leżąca w `F.prototype`, wskazująca z powrotem na `F`. Obiekt ją dziedziczy, nie ma własnej.

**Domknięcie czy prototyp:**

| | Domknięcie | Prototyp |
|---|---|---|
| Pola | prywatne | publiczne |
| Metody | nowa kopia w każdym obiekcie | jedna wspólna dla wszystkich |
| Zmiana metod po fakcie | tylko pojedynczy obiekt | wszystkie istniejące obiekty naraz |

**`'use strict'`** m.in. zabrania niezadeklarowanych zmiennych, zamienia ciche błędy w wyjątki i sprawia, że `this` w zwykłym wywołaniu funkcji jest `undefined`, a nie obiektem globalnym.

### Jak to zrobiono w kodzie

**III.1:** [pojazd_domkniecie.js](3-Prototypy/src/pojazd_domkniecie.js)

```js
function Pojazd(id, max_predkosc) {
    var predkosc = 0;
    this.status = function () { return { id: id, max_predkosc: max_predkosc, predkosc: predkosc, jedzie: predkosc > 0 }; };
    this.start = function (nowa_predkosc) { ... };
    this.stop = function () { ... };
}
```

- `id` i `max_predkosc` to parametry, `predkosc` to zmienna lokalna. Żadne nie trafia do `this`.
- `status()` zwraca nowy obiekt (kopię stanu), więc jego modyfikacja nic nie zmienia w pojeździe.
- `start` rzuca wyjątek dla wartości nieliczbowej lub `<= 0`, a prędkość przycina przez `Math.min`.

Testy: [pojazd_domkniecie_tests.js](3-Prototypy/test/pojazd_domkniecie_tests.js)
- `Object.keys(pojazd)` to tylko `status`, `start`, `stop`; `pojazd.id` jest `undefined`.
- Zapis `pojazd.predkosc = 999` **nie rzuca błędu**, tylko tworzy nową właściwość. `status().predkosc` nadal wynosi 0. To jest „oczekiwany efekt” z instrukcji.

**III.2:** [pojazd_prototyp.js](3-Prototypy/src/pojazd_prototyp.js)

```js
function Pojazd(id, max_predkosc) {
    this.id = id;
    this.max_predkosc = max_predkosc;
    this.predkosc = 0;
}
Pojazd.prototype.status = function () { ... };
```

Testy: [pojazd_prototyp_tests.js](3-Prototypy/test/pojazd_prototyp_tests.js)

| Wymaganie | Co sprawdza test |
|---|---|
| Pola publiczne | odczyt działa; `pojazd.predkosc = 999` widać w `status()` |
| `prototype` | ma go funkcja `Pojazd`, obiekt nie |
| `constructor` | `=== Pojazd`, ale `hasOwnProperty('constructor')` to `false` |
| `_prototype` | `undefined`; prawdziwy prototyp daje `Object.getPrototypeOf` / `__proto__` |
| Dodanie funkcji po utworzeniu obiektu | stary obiekt **widzi** ją |
| Nadpisanie funkcji w prototypie | stary obiekt używa nowej wersji |
| Podmiana całego `Pojazd.prototype` | stary obiekt trzyma stary prototyp, nowe dostają nowy |

Dlaczego tak: obiekt trzyma **referencję** do obiektu prototypu. Modyfikacja tego obiektu jest widoczna, a przypisanie `Pojazd.prototype = {...}` tworzy inny obiekt, o którym stare instancje nie wiedzą.

Testy modyfikujące prototyp czyszczą `require.cache` w `beforeEach`, żeby dostać świeży konstruktor i nie psuć pozostałych testów.

Możliwe pytanie: po podmianie prototypu literałem `{...}` nowe obiekty mają `constructor === Object`, bo nowy prototyp nie ma własnego `constructor`.

---

## Zadanie IV: logika biznesowa biblioteki

### Co trzeba było zrobić

Na klasach, bez bazy danych: `Ksiazka` (autor, tytuł, cena, wydawnictwo, słowa kluczowe) i biblioteka z listą wypożyczeń i zwrotów oraz funkcjami `wypozycz`, `zwroc`, `kto_wypozyczyl`, `szukaj`. Do kolekcji nowoczesne metody zamiast pętli. Testy jednostkowe.

### Wiedza potrzebna

- **Klasy:** `constructor`, metody, gettery, `static`, pola i metody prywatne z `#`. Ciało klasy jest zawsze w trybie strict.
- **`Map`:** słownik z kluczem dowolnego typu. Klucz `1` i `'1'` to różne klucze.
- **Metody tablic:** `map` (przekształć), `filter` (wybierz), `some` (czy którykolwiek), `includes`, `forEach`.
- **Mocha:** `describe` (grupa), `it` (test), `beforeEach` (świeży stan przed każdym testem).
- **Chai:** `to.equal` porównuje przez `===`, `to.eql` porównuje strukturę, `to.have.members` ignoruje kolejność, `to.throw` wymaga **funkcji**: `expect(() => x()).to.throw()`.

### Jak to zrobiono w kodzie

**Klasa [`Ksiazka`](4-Biblioteka/src/ksiazka.js)**

| Element | Realizacja |
|---|---|
| Unikalne id | `static #nastepne_id` (licznik klasy) i prywatne `#id` z samym getterem, więc `ksiazka.id = 100` rzuca `TypeError` |
| Atrybuty | konstruktor przyjmuje obiekt i go dekomponuje z wartościami domyślnymi |
| Walidacja | brak autora lub tytułu rzuca wyjątek |
| Słowa kluczowe | `#normalizuj`: `trim`, `toLowerCase`, `replaceAll(' ', '-')`, więc `'Science Fiction'` pasuje do `'science fiction'` |
| `ma_slowo`, `opis` | dopasowanie słowa i napis do wyświetlania |

**Klasa [`Biblioteka`](4-Biblioteka/src/biblioteka.js)** ma trzy prywatne struktury:

- `#ksiazki`: `Map` id → książka,
- `#wypozyczenia`: `Map` id → `{ czytelnik, data }`, tylko **aktywne** wypożyczenia,
- `#historia`: tablica wszystkich operacji (wypożyczenia i zwroty).

| Funkcja | Działanie |
|---|---|
| `dodaj(...ksiazki)` | przyjmuje obiekty `Ksiazka` lub same dane; zwraca `this`, więc można łączyć wywołania |
| `wypozycz(id, czytelnik, data)` | błąd, gdy książki nie ma albo jest wypożyczona |
| `zwroc(id, data)` | błąd, gdy nie jest wypożyczona; w historii zapisuje, kto ją miał |
| `kto_wypozyczyl(id)` | `this.#wypozyczenia.get(id)?.czytelnik ?? null` |
| `szukaj(...slowa)` | `filter` + `some`, czyli pasuje **dowolne** ze słów (OR) |
| `lista_wypozyczen` | zwraca **kopie** wpisów, więc historii nie da się zepsuć z zewnątrz |

W całym kodzie nie ma ani jednej pętli `for` / `while`.

Testy: [ksiazka_tests.js](4-Biblioteka/test/ksiazka_tests.js) i [biblioteka_tests.js](4-Biblioteka/test/biblioteka_tests.js), łącznie 20.

---

## Zadanie V: konstrukcje języka i Babel

### Co trzeba było zrobić

Użyć co najmniej 10 mechanizmów JS, umieć podać niekompatybilne środowiska, zainstalować Babel z presetem i pokazać różnice w generowanym kodzie.

### Mechanizmy użyte w kodzie (11)

| #   | Mechanizm              | Gdzie                                              | Node od                  | Przeglądarki                        |
| --- | ---------------------- | -------------------------------------------------- | ------------------------ | ----------------------------------- |
| 1   | Klasy                  | `Ksiazka`, `Biblioteka`                            | 6                        | brak w IE11                         |
| 2   | Funkcje strzałkowe     | `map`, `filter`, `some`                            | 4                        | brak w IE11                         |
| 3   | `let` / `const`        | wszędzie, `let` w testach                          | 6                        | IE11 częściowo                      |
| 4   | Parametry domyślne     | `nazwa = 'Biblioteka'`, `data = new Date()`        | 6                        | brak w IE11                         |
| 5   | Dekompozycja           | `const { autor, tytul, wydawnictwo, cena } = this` | 6                        | brak w IE11                         |
| 6   | Interpolacja napisów   | `opis()`, komunikaty błędów                        | 4                        | brak w IE11                         |
| 7   | Parametry resztkowe    | `dodaj(...ksiazki)`, `szukaj(...slowa)`            | 6                        | brak w IE11                         |
| 8   | `this` a `=>`          | `tytuly_ze_strzalka` / `tytuly_z_funkcja`          |                          |                                     |
| 9   | `?.`                   | `kto_wypozyczyl`                                   | 14                       | Chrome 80, Safari 13.1, brak w IE11 |
| 10  | `replaceAll`           | `#normalizuj`                                      | 15                       | Chrome 85, Safari 13.1, brak w IE11 |
| 11  | Prywatne pola i metody | `#id`, `#znajdz`, `#zapisz`                        | 12 (pola), 14.6 (metody) | Chrome 84, Safari 15, brak w IE11   |

Dodatkowo są: `??` (Node 14), spread `[...map.values()]`, gettery, `static`, `Map`.

Z listy w instrukcji brakuje tylko **separatorów w liczbach** (`1_000_000`, Node 12.5). Nie ma też dekompozycji **list** (`const [a, b] = ...`), jest tylko dekompozycja obiektów, ani prywatnych **akcesorów** (`get #x`). Wymóg „co najmniej 10” jest spełniony.

**Punkt 8, najczęściej pytany:**

```js
tytuly_ze_strzalka() { return this.ksiazki.map((k) => `${this.nazwa}: ${k.tytul}`); }
tytuly_z_funkcja()   { return this.ksiazki.map(function (k) { return `${this.nazwa}: ${k.tytul}`; }); }
```

Strzałka nie ma własnego `this`, bierze je z otaczającej metody. Zwykła funkcja dostaje `this` zależne od sposobu wywołania; `map` wywołuje ją bez obiektu, więc w strict `this === undefined` i leci `TypeError`. Druga metoda jest celowo „zepsuta”, a test to potwierdza. Naprawy: strzałka, `.bind(this)`, drugi argument `map`, albo `const self = this`.

### Babel

**Wiedza:** Babel to transpilator, czyli przepisuje nowszą składnię na starszą. `preset-env` wybiera przekształcenia na podstawie `targets`.

- **Transpilacja** dotyczy składni (klasy, `=>`, `?.`, `#pola`).
- **Polyfill** to dopisanie brakującej funkcji biblioteki (`replaceAll`, `Map`, `WeakMap`). Sama transpilacja tego nie robi.

Skrypty w [package.json](4-Biblioteka/package.json), konfiguracje w [babel/](4-Biblioteka/babel):

| Skrypt | Cel | Katalog wynikowy | Co widać |
|---|---|---|---|
| `babel:env` | domyślny | `src_env` | kod prawie bez zmian |
| `babel:chrome` | 2 ostatnie Chrome | `src_chrome` | identyczny jak `src_env` |
| `babel:node12` | Node 12 | `src_node12` | `?.` i `??` rozpisane, `#pola` → `WeakMap`, `#metody` → `WeakSet`; klasy i `=>` zostają |
| `babel:ie11` | IE11 | `src_ie11` | klasy → funkcje, `=>` → `function`, template → `concat`, helpery typu `_classCallCheck` |
| `babel:ie11-polyfill` | IE11 + core-js | `src_ie11_polyfill` | jak wyżej plus `require("core-js/modules/...")` |

Pułapka warta pokazania: w `src_node12` i `src_ie11` wywołanie `replaceAll` **zostaje**, więc na prawdziwym Node 12 kod by się wywrócił. Dopiero wariant z `babel-plugin-polyfill-corejs3` (`usage-global`) dokłada `es.string.replace-all`. Dlatego `core-js` jest w `dependencies` (potrzebny w czasie działania), a Babel w `devDependencies`.

---

## Zadanie VI: bundler (webpack)

### Co trzeba było zrobić

Pokazać konfigurację i uruchomienie bundlera, dev server, hot module reloading, integrację z Babelem i source mapping.

### Wiedza i realizacja

**Bundler** idzie od pliku wejściowego (`entry`), buduje graf zależności z `import` / `require` i skleja je w plik wynikowy.

Aplikacja w [6-Bundler/src](6-Bundler/src) to interfejs do biblioteki z zadania IV:

| Plik | Rola |
|---|---|
| [index.js](6-Bundler/src/index.js) | stan, obsługa zdarzeń, HMR |
| [widok.js](6-Bundler/src/widok.js) | renderowanie HTML |
| [dane.js](6-Bundler/src/dane.js) | import `Biblioteka` z `../../4-Biblioteka` i dane startowe |
| [index.html](6-Bundler/src/index.html), [style.css](6-Bundler/src/style.css) | szablon i style |

`dane.js` używa `import` (ESM) do modułu CommonJS z zadania IV. Webpack obsługuje oba formaty.

**1. Konfiguracja:** [webpack.config.js](6-Bundler/webpack.config.js). Eksportuje funkcję, więc zależy od trybu.

| Opcja | Znaczenie |
|---|---|
| `entry` | punkt startowy `./src/index.js` |
| `output` | `dist/`; w produkcji nazwa z `[contenthash]` (omija cache przeglądarki), `clean: true` czyści katalog |
| `module.rules` | **loadery** przetwarzają pliki: `babel-loader` dla JS; `css-loader` i `style-loader` dla CSS (działają od prawej do lewej) |
| `plugins` | `HtmlWebpackPlugin` generuje `index.html` z wstawionym bundlem |
| `target` | `browserslist:...`, żeby kod samego webpacka też pasował do celu |
| `devtool` | rodzaj source map |
| `devServer` | port 8080, `hot: true` |

`--mode production` minifikuje i usuwa nieużywany kod, `development` zostawia kod czytelny i buduje szybciej.

**2. Dev server** (`npm start`): serwuje aplikację pod `http://localhost:8080`, trzyma wynik w pamięci i obserwuje pliki.

**3. HMR:** podmienia zmieniony moduł w działającej stronie **bez przeładowania**, więc stan (wypożyczenia) zostaje.

```js
let rysuj = renderuj;
if (module.hot) {
    module.hot.accept('./widok', () => {
        rysuj = require('./widok').renderuj;
        odswiez();
    });
}
```

| Zmieniony plik | Efekt |
|---|---|
| `widok.js` | podmiana w locie, stan zostaje |
| `style.css` | podmiana w locie (obsługuje to `style-loader`) |
| `dane.js`, `index.js`, pliki z `4-Biblioteka` | pełne przeładowanie, stan znika |

#### 4. Jak skonfigurować Babel z bundlerem?

Webpack sam rozumie tylko JavaScript i JSON, a składni nie przerabia. Łączy się go z Babelem przez **loader**, czyli moduł przetwarzający plik, zanim trafi on do paczki.

Potrzebne są trzy pakiety w `devDependencies`:

```bash
npm install --save-dev babel-loader @babel/core @babel/preset-env
```

| Pakiet | Rola |
|---|---|
| `@babel/core` | silnik transpilacji |
| `@babel/preset-env` | zestaw przekształceń dobierany do celu |
| `babel-loader` | łącznik między webpackiem a Babelem |

Reguła w [webpack.config.js](6-Bundler/webpack.config.js):

```js
{
    test: /\.js$/,
    exclude: /node_modules/,
    use: {
        loader: 'babel-loader',
        options: {
            presets: [['@babel/preset-env', { targets }]]
        }
    }
}
```

- `test`: regułę stosuj do plików `.js`, także tych z `4-Biblioteka`.
- `exclude`: pomiń zależności z `node_modules`, żeby build był szybszy.
- `targets`: środowisko docelowe, brane z `env.targets` (domyślnie `defaults`).
- `target: 'browserslist:...'` (wyżej w konfiguracji) sprawia, że kod dokładany przez sam webpack też pasuje do celu.

Pokaz różnicy:

```bash
(cd 6-Bundler && npm run build && grep -o "=>" dist/bundle*.js | wc -l)
```

```bash
(cd 6-Bundler && npx webpack --mode production --env targets="ie 11" && grep -o "=>" dist/bundle*.js | wc -l)
```

Domyślnie w paczce jest 13 strzałek, dla IE11 zero, a plik rośnie z ok. 9 KB do ok. 15 KB.

**Ograniczenie:** ta konfiguracja nie dodaje polyfilli, więc np. `replaceAll` zostaje i build „ie 11” nie gwarantuje działania w IE11. Żeby je dodać, trzeba by dołączyć `babel-plugin-polyfill-corejs3` i `core-js`, tak jak w wariancie `babel:ie11-polyfill` z zadania V.

#### 5. Na czym polega source mapping?

Przeglądarka wykonuje nie Twój kod, tylko paczkę: sklejoną, przetranspilowaną i w produkcji zminifikowaną. **Source mapa** to plik w formacie JSON, który wiąże pozycje (linia, kolumna) w paczce z pozycjami w plikach źródłowych.

| Pole mapy | Zawartość |
|---|---|
| `sources` | lista plików źródłowych |
| `sourcesContent` | ich treść |
| `names` | oryginalne nazwy zmiennych i funkcji |
| `mappings` | zakodowane (Base64 VLQ) powiązania pozycji |

Przeglądarka znajduje mapę po komentarzu `//# sourceMappingURL=...` na końcu pliku i wczytuje ją po otwarciu DevTools. Dzięki temu:

- widać oryginalne pliki (`biblioteka.js` z `#polami`),
- można w nich stawiać breakpointy,
- błędy w konsoli wskazują linie źródła, a nie paczki.

Mapa nie zmienia działania programu, służy tylko do debugowania.

| `devtool` | Tryb | Forma |
|---|---|---|
| `eval-source-map` | dev | mapa wbudowana w kod, szybkie przebudowy |
| `source-map` | produkcja | osobny plik `bundle.[hash].js.map` |

Publiczna mapa produkcyjna odsłania kod źródłowy, więc w prawdziwych projektach często nie udostępnia się jej użytkownikom.

Pokaz (mapa i komentarz, który na nią wskazuje):

```bash
(cd 6-Bundler && npm run build && ls dist && tail -c 80 dist/bundle*.js)
```

---

## Testowanie krok po kroku

Komendy uruchamiaj w katalogu `rozwiazanie_lab1`. Każdy blok z `cd` zaczyna się właśnie z tego katalogu.

### Krok 0: przygotowanie

```bash
node -v
```

Potrzebny Node **22.18+** albo **24.11+** (wymaga tego Babel 8; mocha 12 i dev server też mają wysokie progi). Sprawdź to wcześniej na komputerze, na którym będziesz oddawać: Node 14 z przykładu w instrukcji nie wystarczy.

W katalogach nie ma `node_modules`, więc zainstaluj zależności (potrzebny internet):

```bash
(cd 3-Prototypy && npm ci)
```

```bash
(cd 4-Biblioteka && npm ci)
```

```bash
(cd 6-Bundler && npm ci)
```

`npm ci` instaluje dokładnie wersje z `package-lock.json`. Ostrzeżenia `npm audit` się pojawią; nie uruchamiaj przed oddaniem `npm audit fix --force`, bo może podbić wersje i coś popsuć.

### Zadanie III

**1. Wszystkie testy** (oczekiwane: `20 passing`):

```bash
(cd 3-Prototypy && npm test)
```

**2. Tylko prywatność, potem tylko prototypy:**

```bash
(cd 3-Prototypy && npx mocha -g "prywatnosc")
```

```bash
(cd 3-Prototypy && npx mocha -g "prototype")
```

**3. Ręczny pokaz: domknięcie** (oczekiwane: `undefined`, potem `predkosc: 0`):

```bash
(cd 3-Prototypy && node -e "const P=require('./src/pojazd_domkniecie'); const p=new P('A',100); console.log(p.id); p.predkosc=999; console.log(p.status())")
```

**4. Ręczny pokaz: prototyp** (oczekiwane: `A`, potem `bip`):

```bash
(cd 3-Prototypy && node -e "const P=require('./src/pojazd_prototyp'); const p=new P('A',100); console.log(p.id); P.prototype.trabi=()=>'bip'; console.log(p.trabi())")
```

### Zadanie IV

**1. Testy** (oczekiwane: `20 passing`):

```bash
(cd 4-Biblioteka && npm test)
```

**2. Ręczny scenariusz:**

```bash
(cd 4-Biblioteka && node -e "const B=require('./src/biblioteka'); const b=new B().dodaj({autor:'Lem',tytul:'Solaris',slowa_kluczowe:['science fiction']}); b.wypozycz(1,'Jan'); console.log(b.kto_wypozyczyl(1)); b.zwroc(1); console.log(b.kto_wypozyczyl(1), b.szukaj('Science Fiction').length, b.lista_wypozyczen)")
```

Oczekiwane: `Jan`, potem `null 1` i historia z dwoma wpisami.

**3. Pokaz, że test naprawdę coś sprawdza:** w `src/biblioteka.js` zmień `slowa.some(` na `slowa.every(`, uruchom `npm test` (test „dowolnego ze slow” będzie czerwony), cofnij zmianę.

**4. Debugowanie** (opcjonalnie): wstaw `debugger;` w wybranej metodzie, uruchom poniższe, otwórz w Chrome `chrome://inspect` i kliknij „inspect”. Po pokazie usuń `debugger;`.

```bash
(cd 4-Biblioteka && npx mocha --inspect-brk)
```

W VS Code prościej: otwórz katalog, włącz „JavaScript Debug Terminal”, postaw breakpoint i wpisz `npm test`.

### Zadanie V

**1. Wygeneruj wszystkie warianty:**

```bash
(cd 4-Biblioteka && npm run babel:all)
```

**2. Porównaj wyniki:**

```bash
(cd 4-Biblioteka && diff src/ksiazka.js src_node12/ksiazka.js)
```

```bash
(cd 4-Biblioteka && diff src_node12/ksiazka.js src_ie11/ksiazka.js)
```

```bash
(cd 4-Biblioteka && grep -n "?\.\|??" src_env/biblioteka.js src_node12/biblioteka.js)
```

W `src_env` operatory `?.` i `??` zostają, w `src_node12` ich nie ma.

**3. Brak `replaceAll` i polyfill:**

```bash
(cd 4-Biblioteka && grep -n "replaceAll\|replace-all" src_ie11/ksiazka.js src_ie11_polyfill/ksiazka.js)
```

`replaceAll` jest w obu plikach, a `replace-all` z core-js tylko w wariancie polyfill.

**4. Kod po transpilacji nadal działa** (na współczesnym Node; nie dowodzi to działania w IE11):

```bash
(cd 4-Biblioteka && node -e "const B=require('./src_ie11/biblioteka'); console.log(new B().dodaj({autor:'a',tytul:'t'}).ksiazki.length)")
```

**5. Niekompatybilność do podania z pamięci:** `?.` nie działa w Node 12, `replaceAll` w Node 14, klasy w IE11.

### Zadanie VI

**1. Build produkcyjny** (w `dist/` powstaną `bundle.<hash>.js`, `.js.map`, `index.html`):

```bash
(cd 6-Bundler && npm run build && ls dist)
```

**2. Build deweloperski** (czytelny `bundle.js`):

```bash
(cd 6-Bundler && npm run build:dev && ls dist)
```

**3. Wpływ Babela na bundle:**

```bash
(cd 6-Bundler && npm run build && grep -o "=>" dist/bundle*.js | wc -l)
```

```bash
(cd 6-Bundler && npx webpack --mode production --env targets="ie 11" && grep -o "=>" dist/bundle*.js | wc -l)
```

Za pierwszym razem strzałek jest kilkanaście, za drugim 0.

**4. Dev server** (zostaw działający, zatrzymasz przez Ctrl+C):

```bash
(cd 6-Bundler && npm start)
```

Otwórz `http://localhost:8080`.

**5. Aplikacja:** kliknij „Wypożycz”, podaj imię, sprawdź kolumnę „Wypożyczył” i licznik operacji. W polu szukania wpisz `powiesc` i naciśnij Enter (zostają dwie książki). Wyczyść pole, naciśnij Enter.

**6. HMR, stan zostaje:** przy wypożyczonej książce otwórz konsolę (F12), w `src/widok.js` zmień `Operacji w historii:` na `Liczba operacji:` i zapisz. Napis zmienia się sam, wypożyczenie i licznik zostają, a w konsoli jest `Hot updated 1 modules`.

**7. HMR dla CSS:** w `src/style.css` zmień kolor `background`. Tło zmienia się bez przeładowania.

**8. Kontrprzykład:** w `src/dane.js` zmień jakiś tytuł. W konsoli pojawi się `Full reload needed`, strona się przeładuje i wypożyczenia znikną.

**9. Source mapy:** w DevTools naciśnij Cmd+P (Windows: Ctrl+P), otwórz `biblioteka.js`, postaw breakpoint w `wypozycz` i kliknij „Wypożycz”. Zatrzymasz się w oryginalnym kodzie z `#polami`, mimo że przeglądarka wykonuje bundle.

Po pokazach cofnij zmiany w plikach z punktów 6–8.

---

## Na co uważać przy obronie

- **HMR** obejmuje tylko `widok.js` i CSS. To świadome ograniczenie z `module.hot.accept('./widok')`.
- **`innerHTML` bez escapowania** w `widok.js`: imię czytelnika lub fraza z cudzysłowem czy `<` może popsuć HTML (XSS). Poprawka: escapować znaki lub budować elementy przez `textContent`.
- **`src_env` i `src_chrome` są identyczne**, więc różnice pokazuj na `src_env` → `src_node12` → `src_ie11`.
- **Pytanie z zadania II** `--save` czy `--save-dev`: dla mocha i chai `--save-dev`, bo nie są potrzebne w działającej aplikacji.
- W jednym teście jest literówka widoczna w wynikach: „normalixowac” w `ksiazka_tests.js`.
