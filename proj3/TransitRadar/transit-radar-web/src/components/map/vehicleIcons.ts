import L from 'leaflet';
import type { Vehicle } from '../../types/transit';

const EARTH_RADIUS_M = 6_371_000;

function escapeHtml(value: string): string {
  return value.replace(/[&<>"']/g, (char) => `&#${char.charCodeAt(0)};`);
}

export function isTram(routeShortName: string): boolean {
  return /^\d{1,2}$/.test(routeShortName) && Number(routeShortName) < 20;
}

export function createVehicleIcon(vehicle: Vehicle): L.DivIcon {
  const color = isTram(vehicle.routeShortName) ? '#0369a1' : '#e30613';
  return L.divIcon({
    className: 'vehicle-icon',
    iconSize: [30, 20],
    iconAnchor: [15, 10],
    popupAnchor: [0, -10],
    html: `<div style="background:${color};color:#fff;border-radius:6px;font:700 11px/20px system-ui;text-align:center;box-shadow:0 1px 3px rgba(0,0,0,.4)">${escapeHtml(vehicle.routeShortName)}</div>`,
  });
}

export function createTrackedVehicleIcon(vehicle: Vehicle): L.DivIcon {
  return L.divIcon({
    className: 'tracked-vehicle-icon',
    iconSize: [44, 44],
    iconAnchor: [22, 22],
    html: `<div style="position:relative;width:44px;height:44px">
      <div style="position:absolute;inset:0;border-radius:9999px;background:rgba(14,165,233,.25);animation:tracked-pulse 1.5s ease-out infinite"></div>
      <div style="position:absolute;inset:6px;border-radius:9999px;background:#0284c7;border:3px solid #fff;box-shadow:0 2px 6px rgba(0,0,0,.45);display:flex;align-items:center;justify-content:center;transform:rotate(${vehicle.direction}deg)">
        <svg width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M8 1 L14 14 L8 10 L2 14 Z" fill="#fff"/></svg>
      </div>
    </div>`,
  });
}

export function destinationPoint(lat: number, lon: number, bearingDegrees: number, distanceMeters: number): [number, number] {
  const toRad = (deg: number) => (deg * Math.PI) / 180;
  const toDeg = (rad: number) => (rad * 180) / Math.PI;
  const angular = distanceMeters / EARTH_RADIUS_M;
  const bearing = toRad(bearingDegrees);
  const lat1 = toRad(lat);
  const lon1 = toRad(lon);
  const lat2 = Math.asin(Math.sin(lat1) * Math.cos(angular) + Math.cos(lat1) * Math.sin(angular) * Math.cos(bearing));
  const lon2 =
    lon1 + Math.atan2(Math.sin(bearing) * Math.sin(angular) * Math.cos(lat1), Math.cos(angular) - Math.sin(lat1) * Math.sin(lat2));
  return [toDeg(lat2), toDeg(lon2)];
}
