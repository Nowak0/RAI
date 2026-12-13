import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { ViewportBBox } from '../types/transit';
import { STOPS_MIN_ZOOM, isZoomCutOff, toViewportBBox, useMapViewport } from './useMapViewport';

const wrzeszcz: ViewportBBox = { minLat: 54.37, maxLat: 54.38, minLon: 18.6, maxLon: 18.63, zoom: 15 };

describe('isZoomCutOff', () => {
  it('blokuje zapytania poniżej zoomu 14 i przepuszcza od 14 wzwyż', () => {
    expect(STOPS_MIN_ZOOM).toBe(14);
    expect(isZoomCutOff(10)).toBe(true);
    expect(isZoomCutOff(13)).toBe(true);
    expect(isZoomCutOff(14)).toBe(false);
    expect(isZoomCutOff(17)).toBe(false);
  });
});

describe('toViewportBBox', () => {
  it('odczytuje narożniki widoku i zaokrągla je do 4 miejsc', () => {
    const bounds = {
      getSouth: () => 54.371234,
      getNorth: () => 54.389999,
      getWest: () => 18.600049,
      getEast: () => 18.63456,
    };

    expect(toViewportBBox(bounds, 15)).toEqual({
      minLat: 54.3712,
      maxLat: 54.39,
      minLon: 18.6,
      maxLon: 18.6346,
      zoom: 15,
    });
  });
});

describe('useMapViewport', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('aktualizuje granice BBox po czasie debounce i włącza zapytanie dla zoom >= 14', () => {
    const { result } = renderHook(() => useMapViewport({ debounceMs: 300 }));

    expect(result.current.viewport).toBeNull();
    expect(result.current.isQueryEnabled).toBe(false);

    act(() => result.current.updateViewport(wrzeszcz));
    expect(result.current.viewport).toBeNull();

    act(() => vi.advanceTimersByTime(300));
    expect(result.current.viewport).toEqual(wrzeszcz);
    expect(result.current.isZoomCutOff).toBe(false);
    expect(result.current.isQueryEnabled).toBe(true);
  });

  it('łączy szybkie przesunięcia mapy w jedną aktualizację (debouncing)', () => {
    const { result } = renderHook(() => useMapViewport({ debounceMs: 300 }));
    const moved = { ...wrzeszcz, minLat: 54.4, maxLat: 54.41 };

    act(() => result.current.updateViewport(wrzeszcz));
    act(() => vi.advanceTimersByTime(200));
    act(() => result.current.updateViewport(moved));
    act(() => vi.advanceTimersByTime(200));
    expect(result.current.viewport).toBeNull();

    act(() => vi.advanceTimersByTime(100));
    expect(result.current.viewport).toEqual(moved);
  });

  it('natychmiast ustawia flagę odcięcia i blokuje zapytanie, gdy zoom spadnie poniżej 14', () => {
    const { result } = renderHook(() => useMapViewport({ debounceMs: 300 }));

    act(() => result.current.updateViewport(wrzeszcz));
    act(() => vi.advanceTimersByTime(300));
    expect(result.current.isQueryEnabled).toBe(true);

    act(() => result.current.updateViewport({ ...wrzeszcz, minLat: 54.3, maxLat: 54.45, zoom: 13 }));
    expect(result.current.isZoomCutOff).toBe(true);
    expect(result.current.isQueryEnabled).toBe(false);

    act(() => vi.advanceTimersByTime(300));
    expect(result.current.viewport?.zoom).toBe(13);
    expect(result.current.isQueryEnabled).toBe(false);
  });

  it('nie podmienia referencji stanu, gdy granice się nie zmieniły', () => {
    const { result } = renderHook(() => useMapViewport({ debounceMs: 0, initialViewport: wrzeszcz }));
    const initialReference = result.current.viewport;

    act(() => result.current.updateViewport({ ...wrzeszcz }));
    act(() => vi.advanceTimersByTime(0));

    expect(result.current.viewport).toBe(initialReference);
  });
});
