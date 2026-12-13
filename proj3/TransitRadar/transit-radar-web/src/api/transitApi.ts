import { apiFetch } from './apiClient';
import type {
  AuthUser,
  CreateWatchpointInput,
  Departure,
  LoginResponse,
  MapViewport,
  Vehicle,
  ViewportBBox,
  Watchpoint,
  WatchpointFormValues,
  WatchpointWithDepartures,
} from '../types/transit';

export interface Credentials {
  login: string;
  password: string;
}

export const transitApi = {
  register: (credentials: Credentials) =>
    apiFetch<AuthUser>('/api/auth/register', { method: 'POST', body: JSON.stringify(credentials) }),

  login: (credentials: Credentials) =>
    apiFetch<LoginResponse>('/api/auth/login', { method: 'POST', body: JSON.stringify(credentials) }),

  getViewport: ({ minLat, maxLat, minLon, maxLon }: ViewportBBox, signal?: AbortSignal) => {
    const params = new URLSearchParams({
      minLat: String(minLat),
      maxLat: String(maxLat),
      minLon: String(minLon),
      maxLon: String(maxLon),
    });
    return apiFetch<MapViewport>(`/api/ztm/viewport?${params}`, { signal });
  },

  getStopDepartures: (stopId: number, signal?: AbortSignal) =>
    apiFetch<Departure[]>(`/api/ztm/stops/${stopId}/departures`, { signal }),

  getVehicle: (vehicleId: number, signal?: AbortSignal) =>
    apiFetch<Vehicle>(`/api/ztm/vehicles/${vehicleId}`, { signal }),

  getWatchpoints: (signal?: AbortSignal) =>
    apiFetch<WatchpointWithDepartures[]>('/api/watchpoints', { signal }),

  createWatchpoint: (input: CreateWatchpointInput) =>
    apiFetch<Watchpoint>('/api/watchpoints', { method: 'POST', body: JSON.stringify(input) }),

  updateWatchpoint: (id: string, values: WatchpointFormValues) =>
    apiFetch<Watchpoint>(`/api/watchpoints/${id}`, { method: 'PUT', body: JSON.stringify(values) }),

  deleteWatchpoint: (id: string) =>
    apiFetch<void>(`/api/watchpoints/${id}`, { method: 'DELETE' }),
};
