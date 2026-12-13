import { computed, getCurrentScope, onScopeDispose, ref, shallowRef } from 'vue';
import type { ViewportBBox } from '../bridge/types';

export const STOPS_MIN_ZOOM = 14;
export const VIEWPORT_DEBOUNCE_MS = 300;

export interface BoundsLike {
  getSouth(): number;
  getNorth(): number;
  getWest(): number;
  getEast(): number;
}

export function isZoomCutOff(zoom: number, minZoom: number = STOPS_MIN_ZOOM): boolean {
  return zoom < minZoom;
}

export function toViewportBBox(bounds: BoundsLike, zoom: number): ViewportBBox {
  const round = (value: number) => Number(value.toFixed(4));
  return {
    minLat: round(bounds.getSouth()),
    maxLat: round(bounds.getNorth()),
    minLon: round(bounds.getWest()),
    maxLon: round(bounds.getEast()),
    zoom,
  };
}

function isSameViewport(a: ViewportBBox | null, b: ViewportBBox): boolean {
  return (
    a !== null &&
    a.minLat === b.minLat &&
    a.maxLat === b.maxLat &&
    a.minLon === b.minLon &&
    a.maxLon === b.maxLon &&
    a.zoom === b.zoom
  );
}

export function useMapViewport({ debounceMs = VIEWPORT_DEBOUNCE_MS, minZoom = STOPS_MIN_ZOOM } = {}) {
  const viewport = shallowRef<ViewportBBox | null>(null);
  const currentZoom = ref<number | null>(null);
  let timer: ReturnType<typeof setTimeout> | null = null;

  function clearTimer() {
    if (timer !== null) {
      clearTimeout(timer);
      timer = null;
    }
  }

  function updateViewport(next: ViewportBBox) {
    currentZoom.value = next.zoom;
    clearTimer();
    timer = setTimeout(() => {
      timer = null;
      if (!isSameViewport(viewport.value, next)) {
        viewport.value = next;
      }
    }, debounceMs);
  }

  const zoomCutOff = computed(() => currentZoom.value !== null && isZoomCutOff(currentZoom.value, minZoom));
  const isQueryEnabled = computed(
    () => viewport.value !== null && !zoomCutOff.value && !isZoomCutOff(viewport.value.zoom, minZoom),
  );

  if (getCurrentScope()) {
    onScopeDispose(clearTimer);
  }

  return { viewport, currentZoom, minZoom, isZoomCutOff: zoomCutOff, isQueryEnabled, updateViewport };
}
