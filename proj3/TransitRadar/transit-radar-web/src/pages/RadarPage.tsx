import { useMemo } from 'react';
import { DeparturesTable } from '../components/departures/DeparturesTable';
import { TrackedVehiclePanel } from '../components/departures/TrackedVehiclePanel';
import { RadarMap } from '../components/map/RadarMap';
import { DEFAULT_THRESHOLD_SECONDS } from '../components/watchpoints/AddWatchpointForm';
import { Panel } from '../components/ui/Panel';
import { WatchpointBoard } from '../components/watchpoints/WatchpointBoard';
import { useStopDepartures } from '../hooks/useZtmQueries';
import { useZtmWatchpoints } from '../hooks/useZtmWatchpoints';
import { selectIsAuthenticated, useAuthStore } from '../stores/authStore';
import { useRadarStore } from '../stores/radarStore';
import { VueRadarHost } from '../mfe/VueRadarHost';
import type { Departure, Stop } from '../types/transit';

export function RadarPage() {
  const isAuthenticated = useAuthStore(selectIsAuthenticated);
  const selectedStop = useRadarStore((state) => state.selectedStop);
  const selectStop = useRadarStore((state) => state.selectStop);
  const trackedVehicle = useRadarStore((state) => state.trackedVehicle);
  const trackVehicle = useRadarStore((state) => state.trackVehicle);
  const focusOn = useRadarStore((state) => state.focusOn);
  const focusTarget = useRadarStore((state) => state.focusTarget);
  const departuresQuery = useStopDepartures(selectedStop?.stopId ?? null);
  const { watchpointsQuery, createMutation, updateMutation, deleteMutation } = useZtmWatchpoints();

  const watchpoints = watchpointsQuery.data ?? [];
  const watchedStopIds = useMemo(() => new Set(watchpoints.map((w) => w.stopId)), [watchpoints]);
  const alertThresholdSeconds = watchpoints.length
    ? Math.min(...watchpoints.map((w) => w.delayThresholdSeconds))
    : DEFAULT_THRESHOLD_SECONDS;

  const handleWatchStop = (stop: Stop) => {
    createMutation.mutate({
      stopId: stop.stopId,
      customLabel: stop.stopName,
      delayThresholdSeconds: DEFAULT_THRESHOLD_SECONDS,
      filteredLines: [],
      lat: stop.lat,
      lon: stop.lon,
    });
  };

  const handleTrack = (departure: Departure) => {
    if (departure.vehicleId !== null) {
      trackVehicle({
        vehicleId: departure.vehicleId,
        routeShortName: departure.routeShortName,
        headsign: departure.headsign,
        vehicleCode: departure.vehicleCode,
      });
    }
  };

  return (
    <div className="grid gap-4 lg:h-[calc(100vh-6rem)] lg:grid-cols-[minmax(0,1fr)_minmax(380px,460px)]">
      <div className="h-[60vh] lg:h-full">
        <VueRadarHost
          watchedStopIds={[...watchedStopIds]}
          selectedStopId={selectedStop?.stopId ?? null}
          focusedVehicleId={trackedVehicle?.vehicleId ?? null}
          focusTarget={focusTarget}
          delayThresholdSeconds={alertThresholdSeconds}
          onStopSelect={selectStop}
          onWatchStop={handleWatchStop}
          fallback={
            <RadarMap
              watchedStopIds={watchedStopIds}
              isAuthenticated={isAuthenticated}
              onAddWatchpoint={(input) => createMutation.mutateAsync(input)}
              isSavingWatchpoint={createMutation.isPending}
              addWatchpointError={createMutation.error?.message ?? null}
            />
          }
        />
      </div>

      <aside className="space-y-4 lg:overflow-y-auto lg:pr-1" aria-label="Panel odjazdów">
        <TrackedVehiclePanel />

        {createMutation.isError && (
          <p role="alert" className="rounded-xl bg-red-50 px-4 py-3 text-sm text-red-800">
            {createMutation.error.message}
          </p>
        )}

        <Panel
          testId="selected-stop-panel"
          title={selectedStop ? `${selectedStop.stopName} ${selectedStop.stopCode ?? ''}` : 'Wybierz przystanek'}
          subtitle={selectedStop ? `Słupek #${selectedStop.stopId} · odświeżanie co 20 s` : 'Kliknij znacznik przystanku na mapie.'}
          actions={
            selectedStop && (
              <button type="button" onClick={() => selectStop(null)} className="text-xs text-slate-500 hover:text-slate-800">
                Zamknij
              </button>
            )
          }
        >
          {!selectedStop && <p className="text-sm text-slate-500">Brak wybranego przystanku.</p>}
          {selectedStop && departuresQuery.isPending && <p className="text-sm text-slate-500">Pobieranie odjazdów…</p>}
          {selectedStop && departuresQuery.isError && <p className="text-sm text-red-700">{departuresQuery.error.message}</p>}
          {selectedStop && departuresQuery.data && (
            <DeparturesTable
              departures={departuresQuery.data}
              trackedVehicleId={trackedVehicle?.vehicleId}
              onSelectDeparture={handleTrack}
              caption={`Odjazdy z przystanku ${selectedStop.stopName}`}
            />
          )}
        </Panel>

        {isAuthenticated && (
          <section aria-label="Moje punkty przesiadkowe" className="space-y-2">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500">Moje punkty przesiadkowe</h2>
            {watchpointsQuery.isPending && <p className="text-sm text-slate-500">Ładowanie…</p>}
            {watchpointsQuery.isError && <p className="text-sm text-red-700">{watchpointsQuery.error.message}</p>}
            {watchpointsQuery.data && (
              <WatchpointBoard
                watchpoints={watchpoints}
                trackedVehicleId={trackedVehicle?.vehicleId}
                onUpdate={(id, values) => updateMutation.mutateAsync({ id, values })}
                onDelete={(id) => deleteMutation.mutateAsync(id)}
                onSelectDeparture={handleTrack}
                onShowOnMap={(watchpoint) => focusOn(watchpoint.lat, watchpoint.lon)}
              />
            )}
          </section>
        )}
      </aside>
    </div>
  );
}
