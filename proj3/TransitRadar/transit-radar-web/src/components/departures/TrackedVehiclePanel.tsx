import { useTrackedVehicle } from '../../hooks/useZtmQueries';
import { useRadarStore } from '../../stores/radarStore';
import { compassDirection, formatDelay } from '../../utils/format';

export function TrackedVehiclePanel() {
  const trackedVehicle = useRadarStore((state) => state.trackedVehicle);
  const stopTracking = useRadarStore((state) => state.stopTracking);
  const vehicleQuery = useTrackedVehicle(trackedVehicle?.vehicleId ?? null);

  if (!trackedVehicle) {
    return null;
  }

  const vehicle = vehicleQuery.data;

  return (
    <div
      data-testid="tracked-vehicle-panel"
      className="flex items-start justify-between gap-3 rounded-xl border border-sky-200 bg-sky-50 px-4 py-3 text-sm text-sky-900"
    >
      <div>
        <p className="font-semibold">
          Śledzisz pojazd linii {trackedVehicle.routeShortName} → {trackedVehicle.headsign}
        </p>
        {vehicleQuery.isPending && <p className="text-xs">Szukam pozycji GPS…</p>}
        {vehicleQuery.isError && <p className="text-xs text-red-700">{vehicleQuery.error.message}</p>}
        {vehicle && (
          <p className="text-xs">
            #{vehicle.vehicleCode} · {vehicle.speed} km/h · kierunek {compassDirection(vehicle.direction)} ({vehicle.direction}°) ·{' '}
            {formatDelay(vehicle.delay)} · odświeżanie co 10 s
          </p>
        )}
      </div>
      <button
        type="button"
        onClick={stopTracking}
        className="shrink-0 rounded-md border border-sky-300 px-2 py-1 text-xs font-medium hover:bg-sky-100"
      >
        Przestań śledzić
      </button>
    </div>
  );
}
