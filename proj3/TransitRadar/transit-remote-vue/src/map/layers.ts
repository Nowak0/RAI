import L from 'leaflet';
import type { RemoteStop, RemoteVehicle } from '../bridge/types';
import { compassDirection, destinationPoint, escapeHtml, formatDelay, isTram } from './format';

export interface StopPopupActions {
  isAuthenticated: boolean;
  isWatched: boolean;
  onShowDepartures: (stop: RemoteStop) => void;
  onWatch: (stop: RemoteStop) => void;
}

function button(label: string, className: string, onClick: () => void): HTMLButtonElement {
  const element = document.createElement('button');
  element.type = 'button';
  element.className = className;
  element.textContent = label;
  L.DomEvent.on(element, 'click', (event) => {
    L.DomEvent.stop(event);
    onClick();
  });
  return element;
}

export function createStopPopupContent(stop: RemoteStop, actions: StopPopupActions): HTMLElement {
  const root = document.createElement('div');
  root.className = 'tr-popup';

  const title = document.createElement('p');
  title.className = 'tr-popup__title';
  title.textContent = stop.stopCode ? `${stop.stopName} (${stop.stopCode})` : stop.stopName;

  const subtitle = document.createElement('p');
  subtitle.className = 'tr-popup__subtitle';
  subtitle.textContent = `Słupek ZTM #${stop.stopId}`;

  root.append(title, subtitle, button('Pokaż najbliższe odjazdy', 'tr-btn tr-btn--dark', () => actions.onShowDepartures(stop)));

  if (!actions.isAuthenticated) {
    const hint = document.createElement('p');
    hint.className = 'tr-popup__hint';
    hint.textContent = 'Zaloguj się, aby obserwować ten przystanek.';
    root.append(hint);
  } else if (actions.isWatched) {
    const watched = document.createElement('p');
    watched.className = 'tr-popup__watched';
    watched.textContent = '✓ Obserwujesz ten przystanek';
    root.append(watched);
  } else {
    root.append(button('Obserwuj przystanek', 'tr-btn tr-btn--primary', () => actions.onWatch(stop)));
  }

  return root;
}

export function createVehicleIcon(vehicle: RemoteVehicle): L.DivIcon {
  const color = isTram(vehicle.routeShortName) ? '#0369a1' : '#e30613';
  return L.divIcon({
    className: 'tr-vehicle-icon',
    iconSize: [30, 20],
    iconAnchor: [15, 10],
    popupAnchor: [0, -10],
    html: `<div class="tr-vehicle-chip" style="background:${color}">${escapeHtml(vehicle.routeShortName)}</div>`,
  });
}

export function vehiclePopupHtml(vehicle: RemoteVehicle): string {
  return `<div class="tr-popup"><p class="tr-popup__title">Linia ${escapeHtml(vehicle.routeShortName)} → ${escapeHtml(vehicle.headsign)}</p><p class="tr-popup__subtitle">Pojazd #${escapeHtml(vehicle.vehicleCode)} · ${vehicle.speed} km/h · ${escapeHtml(formatDelay(vehicle.delay))}</p></div>`;
}

export function createTrackedVehicleLayers(vehicle: RemoteVehicle): L.Layer[] {
  const position: [number, number] = [vehicle.lat, vehicle.lon];
  const vectorEnd = destinationPoint(vehicle.lat, vehicle.lon, vehicle.direction, 180);
  const icon = L.divIcon({
    className: 'tr-tracked-icon',
    iconSize: [44, 44],
    iconAnchor: [22, 22],
    html: `<div class="tr-tracked"><div class="tr-tracked__pulse"></div><div class="tr-tracked__body" style="transform:rotate(${vehicle.direction}deg)"><svg width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M8 1 L14 14 L8 10 L2 14 Z" fill="#fff"/></svg></div></div>`,
  });

  const marker = L.marker(position, { icon, zIndexOffset: 1000 }).bindTooltip(
    `${escapeHtml(vehicle.routeShortName)} → ${escapeHtml(vehicle.headsign)} · ${vehicle.speed} km/h · ${compassDirection(vehicle.direction)} (${vehicle.direction}°) · ${escapeHtml(formatDelay(vehicle.delay))}`,
    { permanent: true, direction: 'top', offset: [0, -22] },
  );
  const vector = L.polyline([position, vectorEnd], { color: '#0284c7', weight: 4, dashArray: '6 6' });

  return [vector, marker];
}
