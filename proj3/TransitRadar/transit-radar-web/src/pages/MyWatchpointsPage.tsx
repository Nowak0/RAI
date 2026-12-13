import { useNavigate } from 'react-router';
import { Panel } from '../components/ui/Panel';
import { AddWatchpointForm } from '../components/watchpoints/AddWatchpointForm';
import { WatchpointBoard } from '../components/watchpoints/WatchpointBoard';
import { useZtmWatchpoints } from '../hooks/useZtmWatchpoints';
import { useRadarStore } from '../stores/radarStore';
import type { Departure } from '../types/transit';
import { pluralPl } from '../utils/format';

export function MyWatchpointsPage() {
  const navigate = useNavigate();
  const trackVehicle = useRadarStore((state) => state.trackVehicle);
  const trackedVehicle = useRadarStore((state) => state.trackedVehicle);
  const focusOn = useRadarStore((state) => state.focusOn);
  const { watchpointsQuery, createMutation, updateMutation, deleteMutation } = useZtmWatchpoints();
  const watchpoints = watchpointsQuery.data ?? [];
  const totalAlerts = watchpoints.reduce((sum, watchpoint) => sum + watchpoint.alertCount, 0);

  const handleTrack = (departure: Departure) => {
    if (departure.vehicleId === null) {
      return;
    }
    trackVehicle({
      vehicleId: departure.vehicleId,
      routeShortName: departure.routeShortName,
      headsign: departure.headsign,
      vehicleCode: departure.vehicleCode,
    });
    navigate('/radar');
  };

  return (
    <div className="mx-auto max-w-5xl space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Moje punkty przesiadkowe</h1>
          <p className="text-sm text-slate-500">
            Odjazdy na żywo z ZTM Gdańsk, filtrowane po Twoich liniach. Kursy powyżej progu są wyróżnione.
          </p>
        </div>
        <p className="text-sm text-slate-600" aria-live="polite">
          {watchpoints.length} {pluralPl(watchpoints.length, 'punkt', 'punkty', 'punktów')} · {totalAlerts}{' '}
          {pluralPl(totalAlerts, 'alert', 'alerty', 'alertów')}
        </p>
      </div>

      <Panel title="Dodaj punkt przesiadkowy" subtitle="Identyfikator słupka znajdziesz w popupie przystanku na mapie lub na mapa.ztm.gda.pl.">
        <AddWatchpointForm
          onSubmit={(input) => createMutation.mutateAsync(input)}
          isSaving={createMutation.isPending}
          errorMessage={createMutation.error?.message ?? null}
        />
      </Panel>

      {watchpointsQuery.isPending && <p className="text-sm text-slate-500">Ładowanie punktów…</p>}
      {watchpointsQuery.isError && <p className="text-sm text-red-700">{watchpointsQuery.error.message}</p>}
      {watchpointsQuery.data && (
        <WatchpointBoard
          watchpoints={watchpoints}
          trackedVehicleId={trackedVehicle?.vehicleId}
          onUpdate={(id, values) => updateMutation.mutateAsync({ id, values })}
          onDelete={(id) => deleteMutation.mutateAsync(id)}
          onSelectDeparture={handleTrack}
          onShowOnMap={(watchpoint) => {
            focusOn(watchpoint.lat, watchpoint.lon);
            navigate('/radar');
          }}
        />
      )}
    </div>
  );
}
