declare module 'transit_remote_vue/mountRadarMap' {
  import type { RadarBridgeProps, RadarMapHandle } from './radarBridge';

  export function mountRadarMap(container: HTMLElement, initialProps: RadarBridgeProps): RadarMapHandle;
}
