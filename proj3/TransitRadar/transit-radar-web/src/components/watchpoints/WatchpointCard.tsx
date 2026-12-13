import type { ReactNode } from 'react';
import type { WatchpointWithDepartures } from '../../types/transit';
import { formatClock, minutesUntil, pluralPl } from '../../utils/format';
import { LineChips } from '../ui/LineChips';

interface WatchpointCardProps {
  watchpoint: WatchpointWithDepartures;
  onEdit: (watchpointId: string) => void;
  onDelete: (watchpointId: string) => void;
  onShowOnMap?: (watchpoint: WatchpointWithDepartures) => void;
  isBusy?: boolean;
  children?: ReactNode;
}

export function WatchpointCard({ watchpoint, onEdit, onDelete, onShowOnMap, isBusy = false, children }: WatchpointCardProps) {
  const nextDeparture = watchpoint.departures[0];
  const nextInMinutes = minutesUntil(nextDeparture?.estimatedTime ?? nextDeparture?.theoreticalTime);

  return (
    <article
      data-testid="watchpoint-card"
      aria-labelledby={`watchpoint-${watchpoint.id}-title`}
      className="rounded-xl border border-slate-200 bg-white shadow-sm"
    >
      <header className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 px-4 py-3">
        <div className="min-w-0 space-y-1">
          <h3 id={`watchpoint-${watchpoint.id}-title`} className="truncate text-base font-semibold text-slate-900">
            {watchpoint.customLabel}
          </h3>
          <p className="text-xs text-slate-500">
            <span className="font-medium text-slate-700">{watchpoint.stopName ?? 'Przystanek'}</span> · słupek{' '}
            {watchpoint.stopId} · próg alertu {watchpoint.delayThresholdSeconds} s
          </p>
          <LineChips lines={watchpoint.filteredLines} />
        </div>
        <div className="flex shrink-0 gap-2">
          {onShowOnMap && (
            <button
              type="button"
              onClick={() => onShowOnMap(watchpoint)}
              className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
            >
              Na mapie
            </button>
          )}
          <button
            type="button"
            onClick={() => onEdit(watchpoint.id)}
            disabled={isBusy}
            className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
          >
            Edytuj
          </button>
          <button
            type="button"
            onClick={() => onDelete(watchpoint.id)}
            disabled={isBusy}
            className="rounded-md border border-red-200 px-2.5 py-1 text-xs font-medium text-red-700 hover:bg-red-50 disabled:opacity-50"
          >
            Usuń
          </button>
        </div>
      </header>

      <div className="space-y-2 px-4 py-3">
        {!watchpoint.isLiveDataAvailable && (
          <p className="rounded-md bg-amber-50 px-3 py-2 text-sm text-amber-800">
            Dane na żywo z ZTM są chwilowo niedostępne.
          </p>
        )}

        {watchpoint.alertCount > 0 && (
          <p role="alert" className="rounded-md bg-red-50 px-3 py-2 text-sm font-medium text-red-800">
            ⚠ {watchpoint.alertCount} {pluralPl(watchpoint.alertCount, 'kurs przekracza', 'kursy przekraczają', 'kursów przekracza')} Twój próg opóźnienia
          </p>
        )}

        {nextDeparture ? (
          <p className="text-sm text-slate-700" data-testid="next-departure">
            Najbliższy odjazd: <strong>{nextDeparture.routeShortName}</strong> → {nextDeparture.headsign},{' '}
            {formatClock(nextDeparture.estimatedTime ?? nextDeparture.theoreticalTime)}
            {nextInMinutes !== null && ` (za ${nextInMinutes} min)`}
          </p>
        ) : (
          watchpoint.isLiveDataAvailable && <p className="text-sm text-slate-500">Brak nadjeżdżających kursów.</p>
        )}

        {children}
      </div>
    </article>
  );
}
