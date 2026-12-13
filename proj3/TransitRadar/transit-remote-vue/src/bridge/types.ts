export interface RemoteStop {
  stopId: number;
  stopName: string;
  stopDesc: string | null;
  stopCode: string | null;
  lat: number;
  lon: number;
}

export interface RemoteVehicle {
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

export interface MapViewportResponse {
  stops: RemoteStop[];
  vehicles: RemoteVehicle[];
  isStopListTruncated: boolean;
  isVehicleDataAvailable: boolean;
}

export interface ViewportBBox {
  minLat: number;
  maxLat: number;
  minLon: number;
  maxLon: number;
  zoom: number;
}

export interface MapFocusTarget {
  lat: number;
  lon: number;
  zoom: number;
  requestId: number;
}

export interface RadarBridgeProps {
  apiBaseUrl: string;
  jwtToken: string | null;
  isAuthenticated?: boolean;
  watchedStopIds?: number[];
  selectedStopId?: number | null;
  focusedVehicleId?: number | null;
  focusTarget?: MapFocusTarget | null;
  delayThresholdSeconds?: number;
  onStopSelect?: (stop: RemoteStop) => void;
  onWatchStop?: (stop: RemoteStop) => void;
}

export interface RadarMapHandle {
  update: (nextProps: RadarBridgeProps) => void;
  unmount: () => void;
}
