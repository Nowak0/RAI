const EARTH_RADIUS_M = 6_371_000;

export function formatDelay(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined) {
    return 'brak danych';
  }
  if (Math.abs(seconds) < 30) {
    return 'na czas';
  }
  const sign = seconds > 0 ? '+' : '−';
  const absolute = Math.abs(seconds);
  const minutes = Math.floor(absolute / 60);
  const rest = absolute % 60;
  return minutes > 0 ? `${sign}${minutes} min ${rest} s` : `${sign}${rest} s`;
}

export function compassDirection(degrees: number): string {
  const names = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
  return names[Math.round((((degrees % 360) + 360) % 360) / 45) % 8];
}

export function isTram(routeShortName: string): boolean {
  return /^\d{1,2}$/.test(routeShortName) && Number(routeShortName) < 20;
}

export function escapeHtml(value: string): string {
  return value.replace(/[&<>"']/g, (char) => `&#${char.charCodeAt(0)};`);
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
