import type { RadarRemoteModule } from './radarBridge';

export const isRadarRemoteEnabled = import.meta.env.VITE_RADAR_REMOTE !== 'off';

let pending: Promise<RadarRemoteModule> | null = null;

export function loadRadarRemote(): Promise<RadarRemoteModule> {
  if (!isRadarRemoteEnabled) {
    return Promise.reject(new Error('Mikrofrontend mapy jest wyłączony (VITE_RADAR_REMOTE=off).'));
  }

  pending ??= import('transit_remote_vue/mountRadarMap').catch((error: unknown) => {
    pending = null;
    throw error;
  });

  return pending;
}
