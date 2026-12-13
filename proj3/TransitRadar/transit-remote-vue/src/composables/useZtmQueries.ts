import { keepPreviousData, useQuery } from '@tanstack/vue-query';
import { computed, type Ref } from 'vue';
import { apiFetch } from '../api/apiFetch';
import type { MapViewportResponse, RemoteVehicle, ViewportBBox } from '../bridge/types';

export const VEHICLE_REFRESH_MS = 15_000;
export const TRACKED_VEHICLE_REFRESH_MS = 10_000;

export function useViewportQuery(viewport: Ref<ViewportBBox | null>, enabled: Ref<boolean>) {
  return useQuery({
    queryKey: computed(() => [
      'ztm',
      'viewport',
      viewport.value?.minLat,
      viewport.value?.maxLat,
      viewport.value?.minLon,
      viewport.value?.maxLon,
    ]),
    queryFn: ({ signal }) => {
      const bbox = viewport.value!;
      const params = new URLSearchParams({
        minLat: String(bbox.minLat),
        maxLat: String(bbox.maxLat),
        minLon: String(bbox.minLon),
        maxLon: String(bbox.maxLon),
      });
      return apiFetch<MapViewportResponse>(`/api/ztm/viewport?${params}`, signal);
    },
    enabled: computed(() => enabled.value && viewport.value !== null),
    placeholderData: keepPreviousData,
    refetchInterval: VEHICLE_REFRESH_MS,
    staleTime: 10_000,
  });
}

export function useTrackedVehicleQuery(vehicleId: Ref<number | null>) {
  return useQuery({
    queryKey: computed(() => ['ztm', 'vehicle', vehicleId.value]),
    queryFn: ({ signal }) => apiFetch<RemoteVehicle>(`/api/ztm/vehicles/${vehicleId.value}`, signal),
    enabled: computed(() => vehicleId.value !== null),
    refetchInterval: TRACKED_VEHICLE_REFRESH_MS,
    retry: 1,
  });
}
