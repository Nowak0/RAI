import type { Stop } from '../types/transit';

export interface RadarFocusTarget {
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
  focusTarget?: RadarFocusTarget | null;
  delayThresholdSeconds?: number;
  onStopSelect?: (stop: Stop) => void;
  onWatchStop?: (stop: Stop) => void;
}

export interface RadarMapHandle {
  update: (nextProps: RadarBridgeProps) => void;
  unmount: () => void;
}

export interface RadarRemoteModule {
  mountRadarMap: (container: HTMLElement, initialProps: RadarBridgeProps) => RadarMapHandle;
}
