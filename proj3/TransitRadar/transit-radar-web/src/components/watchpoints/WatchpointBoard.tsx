import { useState } from 'react';
import type { Departure, WatchpointFormValues, WatchpointWithDepartures } from '../../types/transit';
import { DeparturesTable } from '../departures/DeparturesTable';
import { WatchpointCard } from './WatchpointCard';
import { WatchpointEditForm } from './WatchpointEditForm';

interface WatchpointBoardProps {
  watchpoints: WatchpointWithDepartures[];
  onUpdate: (watchpointId: string, values: WatchpointFormValues) => Promise<unknown>;
  onDelete: (watchpointId: string) => Promise<unknown>;
  onSelectDeparture?: (departure: Departure, watchpoint: WatchpointWithDepartures) => void;
  onShowOnMap?: (watchpoint: WatchpointWithDepartures) => void;
  trackedVehicleId?: number | null;
  confirmDelete?: (watchpoint: WatchpointWithDepartures) => boolean;
}

export function WatchpointBoard({
  watchpoints,
  onUpdate,
  onDelete,
  onSelectDeparture,
  onShowOnMap,
  trackedVehicleId,
  confirmDelete = (watchpoint) => window.confirm(`Usunąć punkt „${watchpoint.customLabel}”?`),
}: WatchpointBoardProps) {
  const [editingId, setEditingId] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [errorById, setErrorById] = useState<Record<string, string>>({});

  const runForWatchpoint = async (watchpointId: string, action: () => Promise<unknown>) => {
    setBusyId(watchpointId);
    setErrorById((previous) => ({ ...previous, [watchpointId]: '' }));
    try {
      await action();
      return true;
    } catch (error) {
      setErrorById((previous) => ({
        ...previous,
        [watchpointId]: error instanceof Error ? error.message : 'Operacja nie powiodła się.',
      }));
      return false;
    } finally {
      setBusyId(null);
    }
  };

  const handleSave = async (watchpointId: string, values: WatchpointFormValues) => {
    if (await runForWatchpoint(watchpointId, () => onUpdate(watchpointId, values))) {
      setEditingId(null);
    }
  };

  const handleDelete = (watchpointId: string) => {
    const watchpoint = watchpoints.find((candidate) => candidate.id === watchpointId);
    if (watchpoint && confirmDelete(watchpoint)) {
      void runForWatchpoint(watchpointId, () => onDelete(watchpointId));
    }
  };

  if (watchpoints.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-slate-300 bg-white px-4 py-6 text-center text-sm text-slate-500">
        Nie masz jeszcze obserwowanych punktów przesiadkowych. Dodaj przystanek z mapy lub formularza.
      </p>
    );
  }

  return (
    <div className="space-y-3" data-testid="watchpoint-board">
      {watchpoints.map((watchpoint) => (
        <WatchpointCard
          key={watchpoint.id}
          watchpoint={watchpoint}
          isBusy={busyId === watchpoint.id}
          onEdit={(id) => setEditingId((current) => (current === id ? null : id))}
          onDelete={handleDelete}
          onShowOnMap={onShowOnMap}
        >
          {editingId === watchpoint.id ? (
            <WatchpointEditForm
              initialValues={{
                customLabel: watchpoint.customLabel,
                delayThresholdSeconds: watchpoint.delayThresholdSeconds,
                filteredLines: watchpoint.filteredLines,
              }}
              isSaving={busyId === watchpoint.id}
              errorMessage={errorById[watchpoint.id]}
              onSubmit={(values) => void handleSave(watchpoint.id, values)}
              onCancel={() => setEditingId(null)}
            />
          ) : (
            <>
              {errorById[watchpoint.id] && <p className="text-sm text-red-700">{errorById[watchpoint.id]}</p>}
              <DeparturesTable
                departures={watchpoint.departures}
                thresholdSeconds={watchpoint.delayThresholdSeconds}
                trackedVehicleId={trackedVehicleId}
                caption={`Odjazdy – ${watchpoint.customLabel}`}
                onSelectDeparture={onSelectDeparture ? (departure) => onSelectDeparture(departure, watchpoint) : undefined}
              />
            </>
          )}
        </WatchpointCard>
      ))}
    </div>
  );
}
