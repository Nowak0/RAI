import { Link } from 'react-router';
import type { CreateWatchpointInput, Stop } from '../../types/transit';
import { AddWatchpointForm } from '../watchpoints/AddWatchpointForm';

interface StopPopupContentProps {
  stop: Stop;
  isAuthenticated: boolean;
  isWatched: boolean;
  onShowDepartures: (stop: Stop) => void;
  onAddWatchpoint: (input: CreateWatchpointInput) => Promise<unknown>;
  isSaving: boolean;
  errorMessage: string | null;
}

export function StopPopupContent({
  stop,
  isAuthenticated,
  isWatched,
  onShowDepartures,
  onAddWatchpoint,
  isSaving,
  errorMessage,
}: StopPopupContentProps) {
  return (
    <div className="w-60 space-y-2 text-slate-800">
      <div>
        <p className="text-sm font-semibold">
          {stop.stopName} {stop.stopCode && <span className="text-slate-500">({stop.stopCode})</span>}
        </p>
        <p className="text-xs text-slate-500">Słupek ZTM #{stop.stopId}</p>
      </div>
      <button
        type="button"
        onClick={() => onShowDepartures(stop)}
        className="w-full rounded-md bg-slate-800 px-2 py-1 text-xs font-medium text-white hover:bg-slate-700"
      >
        Pokaż najbliższe odjazdy
      </button>
      {!isAuthenticated && (
        <p className="text-xs text-slate-500">
          <Link to="/login" className="font-medium text-sky-700 underline">
            Zaloguj się
          </Link>
          , aby obserwować ten przystanek.
        </p>
      )}
      {isAuthenticated && isWatched && <p className="text-xs font-medium text-emerald-700">✓ Obserwujesz ten przystanek</p>}
      {isAuthenticated && !isWatched && (
        <div className="space-y-1 border-t border-slate-200 pt-2">
          <p className="text-xs font-semibold text-slate-600">Dodaj do obserwowanych</p>
          <AddWatchpointForm compact fixedStop={stop} onSubmit={onAddWatchpoint} isSaving={isSaving} errorMessage={errorMessage} />
        </div>
      )}
    </div>
  );
}
