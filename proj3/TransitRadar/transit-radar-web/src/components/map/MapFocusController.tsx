import { useEffect } from 'react';
import { useMap } from 'react-leaflet';
import type { MapFocusTarget } from '../../stores/radarStore';

export function MapFocusController({ target }: { target: MapFocusTarget | null }) {
  const map = useMap();

  useEffect(() => {
    if (target) {
      map.flyTo([target.lat, target.lon], target.zoom, { duration: 0.8 });
    }
  }, [map, target]);

  return null;
}
