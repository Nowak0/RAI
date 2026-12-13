import { create } from 'zustand';
import type { Stop, TrackedVehicleRequest } from '../types/transit';

export interface MapFocusTarget {
  lat: number;
  lon: number;
  zoom: number;
  requestId: number;
}

interface RadarState {
  selectedStop: Stop | null;
  trackedVehicle: TrackedVehicleRequest | null;
  focusTarget: MapFocusTarget | null;
  selectStop: (stop: Stop | null) => void;
  trackVehicle: (vehicle: TrackedVehicleRequest) => void;
  stopTracking: () => void;
  focusOn: (lat: number, lon: number, zoom?: number) => void;
}

export const useRadarStore = create<RadarState>()((set) => ({
  selectedStop: null,
  trackedVehicle: null,
  focusTarget: null,
  selectStop: (stop) => set({ selectedStop: stop }),
  trackVehicle: (vehicle) => set({ trackedVehicle: vehicle }),
  stopTracking: () => set({ trackedVehicle: null }),
  focusOn: (lat, lon, zoom = 16) =>
    set((state) => ({ focusTarget: { lat, lon, zoom, requestId: (state.focusTarget?.requestId ?? 0) + 1 } })),
}));
