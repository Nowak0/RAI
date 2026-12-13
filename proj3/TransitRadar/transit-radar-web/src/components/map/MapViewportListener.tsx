import { useEffect } from 'react';
import { useMapEvents } from 'react-leaflet';
import { toViewportBBox } from '../../hooks/useMapViewport';
import type { ViewportBBox } from '../../types/transit';

interface MapViewportListenerProps {
  onViewportChange: (bbox: ViewportBBox) => void;
}

export function MapViewportListener({ onViewportChange }: MapViewportListenerProps) {
  const map = useMapEvents({
    moveend: () => onViewportChange(toViewportBBox(map.getBounds(), map.getZoom())),
    zoomend: () => onViewportChange(toViewportBBox(map.getBounds(), map.getZoom())),
  });

  useEffect(() => {
    onViewportChange(toViewportBBox(map.getBounds(), map.getZoom()));
  }, [map, onViewportChange]);

  return null;
}
