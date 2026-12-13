import { useEffect, useMemo, useRef } from 'react';
import { Marker, Polyline, Tooltip, useMap } from 'react-leaflet';
import type { Vehicle } from '../../types/transit';
import { compassDirection, formatDelay } from '../../utils/format';
import { createTrackedVehicleIcon, destinationPoint } from './vehicleIcons';

interface TrackedVehicleLayerProps {
  vehicle: Vehicle;
}

const DIRECTION_VECTOR_METERS = 180;

export function TrackedVehicleLayer({ vehicle }: TrackedVehicleLayerProps) {
  const map = useMap();
  const lastCenteredRef = useRef<string | null>(null);
  const position: [number, number] = [vehicle.lat, vehicle.lon];
  const icon = useMemo(() => createTrackedVehicleIcon(vehicle), [vehicle]);
  const vectorEnd = destinationPoint(vehicle.lat, vehicle.lon, vehicle.direction, DIRECTION_VECTOR_METERS);

  useEffect(() => {
    const key = `${vehicle.vehicleId}:${vehicle.lat}:${vehicle.lon}`;
    if (lastCenteredRef.current === key) {
      return;
    }
    const isFirstFix = !lastCenteredRef.current?.startsWith(`${vehicle.vehicleId}:`);
    lastCenteredRef.current = key;
    if (isFirstFix) {
      map.flyTo([vehicle.lat, vehicle.lon], Math.max(map.getZoom(), 16), { duration: 0.8 });
    } else {
      map.panTo([vehicle.lat, vehicle.lon], { animate: true });
    }
  }, [map, vehicle.vehicleId, vehicle.lat, vehicle.lon]);

  return (
    <>
      <Polyline positions={[position, vectorEnd]} pathOptions={{ color: '#0284c7', weight: 4, dashArray: '6 6' }} />
      <Marker position={position} icon={icon} zIndexOffset={1000}>
        <Tooltip direction="top" offset={[0, -22]} permanent>
          <span className="text-xs font-semibold">
            {vehicle.routeShortName} → {vehicle.headsign} · {vehicle.speed} km/h · {compassDirection(vehicle.direction)} (
            {vehicle.direction}°) · {formatDelay(vehicle.delay)}
          </span>
        </Tooltip>
      </Marker>
    </>
  );
}
