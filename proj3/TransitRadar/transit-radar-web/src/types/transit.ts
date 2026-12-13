export interface AuthUser {
  id: string;
  login: string;
  lastLogonDate?: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: AuthUser;
}

export interface ViewportBBox {
  minLat: number;
  maxLat: number;
  minLon: number;
  maxLon: number;
  zoom: number;
}

export interface Stop {
  stopId: number;
  stopName: string;
  stopDesc: string | null;
  stopCode: string | null;
  lat: number;
  lon: number;
}

export interface Vehicle {
  vehicleId: number;
  vehicleCode: string;
  routeShortName: string;
  headsign: string;
  lat: number;
  lon: number;
  speed: number;
  direction: number;
  delay: number | null;
  generated: string | null;
}

export interface MapViewport {
  stops: Stop[];
  vehicles: Vehicle[];
  isStopListTruncated: boolean;
  isVehicleDataAvailable: boolean;
}

export interface Departure {
  id: string;
  routeShortName: string;
  headsign: string;
  theoreticalTime: string | null;
  estimatedTime: string | null;
  delayInSeconds: number | null;
  vehicleCode: string | null;
  vehicleId: number | null;
  status: string | null;
  isAlertExceeded: boolean;
}

export interface Watchpoint {
  id: string;
  stopId: number;
  customLabel: string;
  lat: number;
  lon: number;
  delayThresholdSeconds: number;
  filteredLines: string[];
  createdAt: string;
}

export interface WatchpointWithDepartures {
  id: string;
  stopId: number;
  stopName: string | null;
  customLabel: string;
  lat: number;
  lon: number;
  delayThresholdSeconds: number;
  filteredLines: string[];
  isLiveDataAvailable: boolean;
  alertCount: number;
  departures: Departure[];
}

export interface WatchpointFormValues {
  customLabel: string;
  delayThresholdSeconds: number;
  filteredLines: string[];
}

export interface CreateWatchpointInput extends WatchpointFormValues {
  stopId: number;
  lat?: number;
  lon?: number;
}

export interface TrackedVehicleRequest {
  vehicleId: number;
  routeShortName: string;
  headsign: string;
  vehicleCode: string | null;
}
