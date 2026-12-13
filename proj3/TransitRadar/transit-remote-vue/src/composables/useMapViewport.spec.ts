import { effectScope } from 'vue';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { ViewportBBox } from '../bridge/types';
import { STOPS_MIN_ZOOM, isZoomCutOff, toViewportBBox, useMapViewport } from './useMapViewport';

const wrzeszcz: ViewportBBox = { minLat: 54.37, maxLat: 54.38, minLon: 18.6, maxLon: 18.63, zoom: 15 };

describe('useMapViewport (composable Vue)', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('blokuje zapytania dla zoom < 14', () => {
    expect(STOPS_MIN_ZOOM).toBe(14);
    expect(isZoomCutOff(13)).toBe(true);
    expect(isZoomCutOff(14)).toBe(false);
  });

  it('zaokrągla narożniki widoku do 4 miejsc po przecinku', () => {
    const bounds = { getSouth: () => 54.371234, getNorth: () => 54.389999, getWest: () => 18.600049, getEast: () => 18.63456 };

    expect(toViewportBBox(bounds, 15)).toEqual({ minLat: 54.3712, maxLat: 54.39, minLon: 18.6, maxLon: 18.6346, zoom: 15 });
  });

  it('aktualizuje BBox po debounce i od razu ustawia flagę odcięcia', () => {
    const scope = effectScope();
    const viewport = scope.run(() => useMapViewport({ debounceMs: 300 }))!;

    viewport.updateViewport(wrzeszcz);
    expect(viewport.viewport.value).toBeNull();
    vi.advanceTimersByTime(300);
    expect(viewport.viewport.value).toEqual(wrzeszcz);
    expect(viewport.isQueryEnabled.value).toBe(true);

    viewport.updateViewport({ ...wrzeszcz, zoom: 12 });
    expect(viewport.isZoomCutOff.value).toBe(true);
    expect(viewport.isQueryEnabled.value).toBe(false);

    scope.stop();
  });

  it('anuluje oczekującą aktualizację po zniszczeniu zakresu efektów', () => {
    const scope = effectScope();
    const viewport = scope.run(() => useMapViewport({ debounceMs: 300 }))!;

    viewport.updateViewport(wrzeszcz);
    scope.stop();
    vi.advanceTimersByTime(300);

    expect(viewport.viewport.value).toBeNull();
  });
});
