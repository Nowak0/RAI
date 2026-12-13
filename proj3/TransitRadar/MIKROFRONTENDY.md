# Mikrofrontendy w TransitRadar – notatka techniczna

Notatka opisuje, jak działa bonus **Micro-Frontends (+15 pkt)**: z czego się składa, jak przebiega ładowanie w przeglądarce, jak pisze się stronę hosta w React i stronę remote w Vue. Wyjaśnia też, dlaczego wybrałem każde z rozwiązań. Opis dotyczy kodu w repozytorium, a ścieżki są względne wobec folderu `TransitRadar/`.

---

## 1. O co chodzi w tym zadaniu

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

## 2. Obraz całości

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

## 3. Module Federation – jak kod trafia z jednej aplikacji do drugiej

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

## 4. Strona remote (Vue) – jak jest zbudowana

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

## 5. Strona hosta (React) – jak się to pisze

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

## 6. Komunikacja między frameworkami – dlaczego propsy i callbacki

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

## 7. CORS – trzy miejsca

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

## 8. Testy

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

## 9. Docker

`docker-compose.yml` ma trzy kontenery. Remote jest osobnym kontenerem, co przy MFE jest naturalne, bo każda aplikacja wdraża się sama:

| Serwis | Obraz | Port | Uwagi |
|---|---|---|---|
| `api` | `aspnet:8.0` | 5081 → 8080 | dopuszcza CORS dla `http://localhost:5173` |
| `remote` | `node:22-alpine` → `nginx:1.27-alpine` | 5001 → 80 | `vite build`, nagłówki CORS i cache w `nginx.conf` |
| `web` | `node:22-alpine` → `nginx:1.27-alpine` | 5173 → 80 | `ARG VITE_API_URL` i `ARG VITE_RADAR_REMOTE_ENTRY` wbudowywane w czasie buildu |

Adres remote w hoście jest ustalany **w czasie buildu** (`ARG`), bo Vite zamienia `import.meta.env.*` na stałe. Trzeba podać adres, pod którym **przeglądarka** widzi remote (`http://localhost:5001/remoteEntry.js`), a nie nazwę serwisu w sieci Dockera (`http://remote`). Kod federacji wykonuje się w przeglądarce użytkownika, a nie w kontenerze.

Sprawdzone: wszystkie trzy obrazy budują się z `docker compose up --build`, `remoteEntry.js` zwraca 200 z `Access-Control-Allow-Origin: *`, a z originu 5173 przechodzą rejestracja, logowanie i viewport.

---

## 10. Jak napisać to od zera – kolejność kroków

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

## 11. Problemy, na które trafiłem, i ich przyczyny

| Objaw | Przyczyna | Naprawa |
|---|---|---|
| Kafelki OSM pokrywają tylko część panelu | Leaflet zmierzył kontener, zanim CSS gridu hosta nadał mu ostateczny rozmiar | `ResizeObserver` → `map.invalidateSize()` |
| Popup przystanku zamyka się co 15 s | odświeżenie pojazdów przerysowywało też warstwę przystanków | rysowanie przystanków tylko przy zmianie `stopsSignature` i ponowne otwarcie popupu |
| Mapa resetuje zoom po kliknięciu „śledź” | (ryzyko w wersji z przykładu zadania) ponowny `mount` przy każdej zmianie propsów | jeden `mount` i `update()` przez Pinię |
| Test remote sprawdzający treść `<style>` dostawał pusty string | w Vitest z `css: false` import `?inline` zwraca pusty CSS | test sprawdza obecność i usunięcie elementu `<style>`, a nie jego treść |
| Testy Vitest hosta zależałyby od serwera 5001 | wtyczka federacji próbowałaby rozwiązać `transit_remote_vue` | wtyczka wyłączona przy `VITEST` i mock `loadRadarRemote` |
| `npm ci` w Dockerze: `Missing: @emnapi/core` | lockfile z macOS bez wpisów zależności opcjonalnego pakietu wasm Vite 8 | lockfile naprawiony w kontenerze Linux (opis w `DOKUMENTACJA.md`, §11) |

---

## 12. Pytania, które mogą paść przy oddawaniu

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

## 13. Mapa plików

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
