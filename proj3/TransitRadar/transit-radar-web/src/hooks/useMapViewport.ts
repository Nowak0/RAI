import { useCallback, useEffect, useRef, useState } from 'react';
import type { ViewportBBox } from '../types/transit';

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

export function isSameViewport(a: ViewportBBox | null, b: ViewportBBox | null): boolean {
  return (
    a !== null &&
    b !== null &&
    a.minLat === b.minLat &&
    a.maxLat === b.maxLat &&
    a.minLon === b.minLon &&
    a.maxLon === b.maxLon &&
    a.zoom === b.zoom
  );
}

interface UseMapViewportOptions {
  debounceMs?: number;
  minZoom?: number;
  initialViewport?: ViewportBBox | null;
}

export function useMapViewport({
  debounceMs = VIEWPORT_DEBOUNCE_MS,
  minZoom = STOPS_MIN_ZOOM,
  initialViewport = null,
}: UseMapViewportOptions = {}) {
  const [viewport, setViewport] = useState<ViewportBBox | null>(initialViewport);
  const [currentZoom, setCurrentZoom] = useState<number | null>(initialViewport?.zoom ?? null);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const updateViewport = useCallback(
    (next: ViewportBBox) => {
      setCurrentZoom(next.zoom);
      if (timerRef.current !== null) {
        clearTimeout(timerRef.current);
      }
      timerRef.current = setTimeout(() => {
        timerRef.current = null;
        setViewport((previous) => (isSameViewport(previous, next) ? previous : next));
      }, debounceMs);
    },
    [debounceMs],
  );

  useEffect(
    () => () => {
      if (timerRef.current !== null) {
        clearTimeout(timerRef.current);
      }
    },
    [],
  );

  const zoomCutOff = currentZoom !== null && isZoomCutOff(currentZoom, minZoom);

  return {
    viewport,
    currentZoom,
    minZoom,
    isZoomCutOff: zoomCutOff,
    isQueryEnabled: viewport !== null && !zoomCutOff && !isZoomCutOff(viewport.zoom, minZoom),
    updateViewport,
  };
}
