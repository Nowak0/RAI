import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { transitApi } from '../api/transitApi';
import type { ViewportBBox } from '../types/transit';

export const VEHICLE_REFRESH_MS = 15_000;
export const TRACKED_VEHICLE_REFRESH_MS = 10_000;
export const DEPARTURES_REFRESH_MS = 20_000;

export const ztmQueryKeys = {
  viewport: (bbox: ViewportBBox | null) =>
    ['ztm', 'viewport', bbox?.minLat, bbox?.maxLat, bbox?.minLon, bbox?.maxLon] as const,
  departures: (stopId: number | null) => ['ztm', 'departures', stopId] as const,
  vehicle: (vehicleId: number | null) => ['ztm', 'vehicle', vehicleId] as const,
};

export function useZtmViewport(viewport: ViewportBBox | null, enabled: boolean) {
  return useQuery({
    queryKey: ztmQueryKeys.viewport(viewport),
    queryFn: ({ signal }) => transitApi.getViewport(viewport!, signal),
    enabled: enabled && viewport !== null,
    placeholderData: keepPreviousData,
    refetchInterval: VEHICLE_REFRESH_MS,
    staleTime: 10_000,
  });
}

export function useStopDepartures(stopId: number | null) {
  return useQuery({
    queryKey: ztmQueryKeys.departures(stopId),
    queryFn: ({ signal }) => transitApi.getStopDepartures(stopId!, signal),
    enabled: stopId !== null,
    refetchInterval: DEPARTURES_REFRESH_MS,
  });
}

export function useTrackedVehicle(vehicleId: number | null) {
  return useQuery({
    queryKey: ztmQueryKeys.vehicle(vehicleId),
    queryFn: ({ signal }) => transitApi.getVehicle(vehicleId!, signal),
    enabled: vehicleId !== null,
    refetchInterval: TRACKED_VEHICLE_REFRESH_MS,
    retry: 1,
  });
}
