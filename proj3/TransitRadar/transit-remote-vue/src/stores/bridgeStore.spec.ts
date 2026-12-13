import { createPinia, setActivePinia } from 'pinia';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { RemoteStop } from '../bridge/types';
import { DEFAULT_DELAY_THRESHOLD_SECONDS, useBridgeStore } from './bridgeStore';

const stop: RemoteStop = { stopId: 2019, stopName: 'Miszewskiego', stopDesc: null, stopCode: '01', lat: 54.37585, lon: 18.61515 };

describe('bridgeStore (Pinia)', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
  });

  it('przyjmuje propsy hosta i normalizuje adres API', () => {
    const bridge = useBridgeStore();

    bridge.apply({ apiBaseUrl: 'http://localhost:5081/', jwtToken: 'jwt', watchedStopIds: [2019, 1475], focusedVehicleId: 489 });

    expect(bridge.apiBaseUrl).toBe('http://localhost:5081');
    expect(bridge.isAuthenticated).toBe(true);
    expect(bridge.watchedStopIdSet.has(1475)).toBe(true);
    expect(bridge.focusedVehicleId).toBe(489);
    expect(bridge.delayThresholdSeconds).toBe(DEFAULT_DELAY_THRESHOLD_SECONDS);
  });

  it('nie podmienia referencji listy obserwowanych, gdy zawartość się nie zmieniła', () => {
    const bridge = useBridgeStore();
    bridge.apply({ apiBaseUrl: '', jwtToken: null, watchedStopIds: [2019, 1475] });
    const firstReference = bridge.watchedStopIds;

    bridge.apply({ apiBaseUrl: '', jwtToken: null, watchedStopIds: [1475, 2019] });

    expect(bridge.watchedStopIds).toBe(firstReference);
  });

  it('przekazuje zdarzenia mapy do callbacków hosta', () => {
    const bridge = useBridgeStore();
    const onStopSelect = vi.fn();
    const onWatchStop = vi.fn();
    bridge.apply({ apiBaseUrl: '', jwtToken: null, onStopSelect, onWatchStop });

    bridge.selectStop(stop);
    bridge.watchStop(stop);

    expect(onStopSelect).toHaveBeenCalledWith(stop);
    expect(onWatchStop).toHaveBeenCalledWith(stop);
  });
});
