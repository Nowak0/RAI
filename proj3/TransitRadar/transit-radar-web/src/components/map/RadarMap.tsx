import { useMemo } from 'react';
import { CircleMarker, MapContainer, Marker, Popup, TileLayer } from 'react-leaflet';
import { useMapViewport } from '../../hooks/useMapViewport';
import { useTrackedVehicle, useZtmViewport } from '../../hooks/useZtmQueries';
import { useRadarStore } from '../../stores/radarStore';
import type { CreateWatchpointInput, Stop } from '../../types/transit';
import { formatDelay } from '../../utils/format';
import { MapFocusController } from './MapFocusController';
import { MapViewportListener } from './MapViewportListener';
import { StopPopupContent } from './StopPopupContent';
import { TrackedVehicleLayer } from './TrackedVehicleLayer';
import { createVehicleIcon } from './vehicleIcons';

export const GDANSK_CENTER: [number, number] = [54.3745, 18.6175];
export const INITIAL_ZOOM = 15;

interface RadarMapProps {
  watchedStopIds: Set<number>;
  isAuthenticated: boolean;
  onAddWatchpoint: (input: CreateWatchpointInput) => Promise<unknown>;
  isSavingWatchpoint: boolean;
  addWatchpointError: string | null;
}

export function RadarMap({ watchedStopIds, isAuthenticated, onAddWatchpoint, isSavingWatchpoint, addWatchpointError }: RadarMapProps) {
  const { viewport, isZoomCutOff, isQueryEnabled, updateViewport } = useMapViewport();
  const viewportQuery = useZtmViewport(viewport, isQueryEnabled);
  const selectStop = useRadarStore((state) => state.selectStop);
  const selectedStop = useRadarStore((state) => state.selectedStop);
  const trackedVehicle = useRadarStore((state) => state.trackedVehicle);
  const focusTarget = useRadarStore((state) => state.focusTarget);
  const trackedVehicleQuery = useTrackedVehicle(trackedVehicle?.vehicleId ?? null);

  const visibleData = isZoomCutOff ? undefined : viewportQuery.data;
  const vehicles = useMemo(
    () => (visibleData?.vehicles ?? []).filter((vehicle) => vehicle.vehicleId !== trackedVehicle?.vehicleId),
    [visibleData, trackedVehicle?.vehicleId],
  );

  const handleShowDepartures = (stop: Stop) => selectStop(stop);

  return (
    <div
      data-testid="radar-map"
      className="relative h-full min-h-[420px] w-full overflow-hidden rounded-xl border border-slate-200 shadow-sm"
    >
      <MapContainer center={GDANSK_CENTER} zoom={INITIAL_ZOOM} minZoom={10} maxZoom={19} preferCanvas className="h-full w-full">
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        <MapViewportListener onViewportChange={updateViewport} />
        <MapFocusController target={focusTarget} />

        {visibleData?.stops.map((stop) => {
          const isWatched = watchedStopIds.has(stop.stopId);
          const isSelected = selectedStop?.stopId === stop.stopId;
          return (
            <CircleMarker
              key={stop.stopId}
              center={[stop.lat, stop.lon]}
              radius={isSelected ? 9 : 6}
              pathOptions={{
                color: isWatched ? '#e30613' : '#1e293b',
                weight: isWatched || isSelected ? 3 : 1.5,
                fillColor: isSelected ? '#0ea5e9' : '#ffffff',
                fillOpacity: 0.95,
              }}
            >
              <Popup>
                <StopPopupContent
                  stop={stop}
                  isAuthenticated={isAuthenticated}
                  isWatched={isWatched}
                  onShowDepartures={handleShowDepartures}
                  onAddWatchpoint={onAddWatchpoint}
                  isSaving={isSavingWatchpoint}
                  errorMessage={addWatchpointError}
                />
              </Popup>
            </CircleMarker>
          );
        })}

        {vehicles.map((vehicle) => (
          <Marker key={vehicle.vehicleId} position={[vehicle.lat, vehicle.lon]} icon={createVehicleIcon(vehicle)}>
            <Popup>
              <div className="text-xs">
                <p className="font-semibold">
                  Linia {vehicle.routeShortName} → {vehicle.headsign}
                </p>
                <p>
                  Pojazd #{vehicle.vehicleCode} · {vehicle.speed} km/h · {formatDelay(vehicle.delay)}
                </p>
              </div>
            </Popup>
          </Marker>
        ))}

        {trackedVehicleQuery.data && <TrackedVehicleLayer vehicle={trackedVehicleQuery.data} />}
      </MapContainer>

      {isZoomCutOff && (
        <div
          role="alert"
          className="pointer-events-none absolute left-14 right-4 top-3 z-[1000] mx-auto max-w-md rounded-lg bg-amber-100/95 px-4 py-3 text-center text-sm font-medium text-amber-900 shadow-lg"
        >
          Mapa jest zbyt oddalona – przybliż ją do widoku dzielnicy, aby załadować przystanki
        </div>
      )}

      <div
        data-testid="map-status"
        className="pointer-events-none absolute bottom-6 left-3 z-[1000] rounded-md bg-white/90 px-2 py-1 text-xs text-slate-600 shadow"
      >
        {isZoomCutOff
          ? 'Zapytania wstrzymane'
          : viewportQuery.isFetching
            ? 'Ładowanie wycinka mapy…'
            : viewportQuery.isError
              ? `Błąd: ${viewportQuery.error.message}`
              : `${visibleData?.stops.length ?? 0} przystanków · ${visibleData?.vehicles.length ?? 0} pojazdów`}
      </div>
    </div>
  );
}
