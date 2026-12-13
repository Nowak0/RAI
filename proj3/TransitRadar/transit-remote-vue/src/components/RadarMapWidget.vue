<script setup lang="ts">
import L from 'leaflet';
import { computed, onBeforeUnmount, onMounted, shallowRef, toRef, useTemplateRef, watch } from 'vue';
import type { RemoteStop, RemoteVehicle } from '../bridge/types';
import { toViewportBBox, useMapViewport } from '../composables/useMapViewport';
import { useTrackedVehicleQuery, useViewportQuery } from '../composables/useZtmQueries';
import { compassDirection, formatDelay } from '../map/format';
import { createStopPopupContent, createTrackedVehicleLayers, createVehicleIcon, vehiclePopupHtml } from '../map/layers';
import { useBridgeStore } from '../stores/bridgeStore';

const GDANSK_CENTER: L.LatLngTuple = [54.3745, 18.6175];
const INITIAL_ZOOM = 15;

const bridge = useBridgeStore();
const mapElement = useTemplateRef<HTMLDivElement>('mapElement');
const map = shallowRef<L.Map | null>(null);
const stopsLayer = L.layerGroup();
const vehiclesLayer = L.layerGroup();
const trackedLayer = L.layerGroup();
let lastTrackedKey: string | null = null;
let resizeObserver: ResizeObserver | null = null;

const { viewport, isZoomCutOff, isQueryEnabled, updateViewport } = useMapViewport();
const viewportQuery = useViewportQuery(viewport, isQueryEnabled);
const trackedVehicleQuery = useTrackedVehicleQuery(toRef(bridge, 'focusedVehicleId'));

const visibleData = computed(() => (isZoomCutOff.value ? undefined : viewportQuery.data.value));
const trackedVehicle = computed<RemoteVehicle | undefined>(() =>
  bridge.focusedVehicleId === null ? undefined : trackedVehicleQuery.data.value,
);

const statusText = computed(() => {
  if (isZoomCutOff.value) {
    return 'Zapytania wstrzymane';
  }
  if (viewportQuery.isFetching.value) {
    return 'Ładowanie wycinka mapy…';
  }
  if (viewportQuery.isError.value) {
    return `Błąd: ${viewportQuery.error.value?.message}`;
  }
  return `${visibleData.value?.stops.length ?? 0} przystanków · ${visibleData.value?.vehicles.length ?? 0} pojazdów`;
});

function emitViewport() {
  if (map.value) {
    updateViewport(toViewportBBox(map.value.getBounds(), map.value.getZoom()));
  }
}

let openStopId: number | null = null;

function drawStops(stops: RemoteStop[]) {
  const stopToReopen = openStopId;
  stopsLayer.clearLayers();
  openStopId = stopToReopen;
  for (const stop of stops) {
    const isWatched = bridge.watchedStopIdSet.has(stop.stopId);
    const isSelected = bridge.selectedStopId === stop.stopId;
    const marker = L.circleMarker([stop.lat, stop.lon], {
      radius: isSelected ? 9 : 6,
      color: isWatched ? '#e30613' : '#1e293b',
      weight: isWatched || isSelected ? 3 : 1.5,
      fillColor: isSelected ? '#0ea5e9' : '#ffffff',
      fillOpacity: 0.95,
    })
      .bindPopup(() =>
        createStopPopupContent(stop, {
          isAuthenticated: bridge.isAuthenticated,
          isWatched: bridge.watchedStopIdSet.has(stop.stopId),
          onShowDepartures: (selected) => bridge.selectStop(selected),
          onWatch: (selected) => {
            bridge.watchStop(selected);
            map.value?.closePopup();
          },
        }),
      )
      .on('popupopen', () => {
        openStopId = stop.stopId;
      })
      .on('popupclose', () => {
        if (openStopId === stop.stopId) {
          openStopId = null;
        }
      })
      .addTo(stopsLayer);

    if (stop.stopId === stopToReopen) {
      marker.openPopup();
    }
  }
}

function drawVehicles(vehicles: RemoteVehicle[]) {
  vehiclesLayer.clearLayers();
  for (const vehicle of vehicles) {
    if (vehicle.vehicleId === bridge.focusedVehicleId) {
      continue;
    }
    L.marker([vehicle.lat, vehicle.lon], { icon: createVehicleIcon(vehicle) })
      .bindPopup(vehiclePopupHtml(vehicle))
      .addTo(vehiclesLayer);
  }
}

function drawTrackedVehicle(vehicle: RemoteVehicle | undefined) {
  trackedLayer.clearLayers();
  if (!vehicle || !map.value) {
    lastTrackedKey = null;
    return;
  }
  createTrackedVehicleLayers(vehicle).forEach((layer) => layer.addTo(trackedLayer));

  const key = `${vehicle.vehicleId}:${vehicle.lat}:${vehicle.lon}`;
  if (key === lastTrackedKey) {
    return;
  }
  const isFirstFix = !lastTrackedKey?.startsWith(`${vehicle.vehicleId}:`);
  lastTrackedKey = key;
  if (isFirstFix) {
    map.value.flyTo([vehicle.lat, vehicle.lon], Math.max(map.value.getZoom(), 16), { duration: 0.8 });
  } else {
    map.value.panTo([vehicle.lat, vehicle.lon], { animate: true });
  }
}

onMounted(() => {
  const instance = L.map(mapElement.value!, {
    center: GDANSK_CENTER,
    zoom: INITIAL_ZOOM,
    minZoom: 10,
    maxZoom: 19,
    preferCanvas: true,
  });
  L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
  }).addTo(instance);
  stopsLayer.addTo(instance);
  vehiclesLayer.addTo(instance);
  trackedLayer.addTo(instance);
  instance.on('moveend zoomend', emitViewport);
  map.value = instance;
  if (typeof ResizeObserver !== 'undefined') {
    resizeObserver = new ResizeObserver(() => instance.invalidateSize());
    resizeObserver.observe(mapElement.value!);
  }
  emitViewport();
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  resizeObserver = null;
  map.value?.off();
  map.value?.remove();
  map.value = null;
});

const stopsSignature = computed(() =>
  [
    (visibleData.value?.stops ?? []).map((stop) => stop.stopId).join(','),
    bridge.watchedStopIds.join(','),
    bridge.selectedStopId,
    bridge.isAuthenticated,
  ].join('|'),
);

watch(stopsSignature, () => drawStops(visibleData.value?.stops ?? []));

watch([visibleData, () => bridge.focusedVehicleId], ([data]) => drawVehicles(data?.vehicles ?? []));

watch(trackedVehicle, drawTrackedVehicle);

watch(
  () => bridge.focusTarget,
  (target) => {
    if (target && map.value) {
      map.value.flyTo([target.lat, target.lon], target.zoom, { duration: 0.8 });
    }
  },
);
</script>

<template>
  <div class="tr-shell" data-testid="radar-map" data-mfe="transit_remote_vue">
    <div ref="mapElement" class="tr-map" />

    <div v-if="isZoomCutOff" role="alert" class="tr-cutoff">
      Mapa jest zbyt oddalona – przybliż ją do widoku dzielnicy, aby załadować przystanki
    </div>

    <div v-if="trackedVehicle" class="tr-tracked-info" data-testid="remote-tracked-info">
      <strong>{{ trackedVehicle.routeShortName }} → {{ trackedVehicle.headsign }}</strong>
      <span>{{ trackedVehicle.speed }} km/h · {{ compassDirection(trackedVehicle.direction) }}</span>
      <span v-delay-badge="{ delay: trackedVehicle.delay, threshold: bridge.delayThresholdSeconds }">
        {{ formatDelay(trackedVehicle.delay) }}
      </span>
    </div>

    <div class="tr-status" data-testid="map-status">{{ statusText }}</div>
    <div class="tr-badge" title="Mikrofrontend Vue 3.5 + Pinia ładowany przez Module Federation">Vue MFE</div>
  </div>
</template>
