import type { Departure, WatchpointWithDepartures } from '../types/transit';

const inMinutes = (minutes: number) => new Date(Date.now() + minutes * 60_000).toISOString();

export function makeDeparture(overrides: Partial<Departure> = {}): Departure {
  return {
    id: 'T1R6',
    routeShortName: '6',
    headsign: 'Jelitkowo',
    theoreticalTime: inMinutes(3),
    estimatedTime: inMinutes(7),
    delayInSeconds: 240,
    vehicleCode: '1044',
    vehicleId: 479,
    status: 'REALTIME',
    isAlertExceeded: true,
    ...overrides,
  };
}

export function makeWatchpoint(overrides: Partial<WatchpointWithDepartures> = {}): WatchpointWithDepartures {
  return {
    id: 'wp-1',
    stopId: 2019,
    stopName: 'Miszewskiego',
    customLabel: 'Powrót z Wydziału ETI',
    lat: 54.37585,
    lon: 18.61515,
    delayThresholdSeconds: 180,
    filteredLines: ['6', '12'],
    isLiveDataAvailable: true,
    alertCount: 1,
    departures: [
      makeDeparture({ id: 'a', routeShortName: '12', headsign: 'Zaspa', estimatedTime: inMinutes(4), delayInSeconds: -60, vehicleId: 489, isAlertExceeded: false }),
      makeDeparture(),
    ],
    ...overrides,
  };
}
