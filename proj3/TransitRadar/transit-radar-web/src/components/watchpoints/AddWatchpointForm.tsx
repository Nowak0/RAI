import { useState, type FormEvent } from 'react';
import type { CreateWatchpointInput, Stop } from '../../types/transit';
import { parseLines } from '../../utils/format';

interface AddWatchpointFormProps {
  onSubmit: (input: CreateWatchpointInput) => Promise<unknown>;
  fixedStop?: Stop;
  isSaving?: boolean;
  errorMessage?: string | null;
  compact?: boolean;
}

export const DEFAULT_THRESHOLD_SECONDS = 180;

export function AddWatchpointForm({ onSubmit, fixedStop, isSaving = false, errorMessage, compact = false }: AddWatchpointFormProps) {
  const [stopId, setStopId] = useState(fixedStop ? String(fixedStop.stopId) : '');
  const [customLabel, setCustomLabel] = useState(fixedStop?.stopName ?? '');
  const [threshold, setThreshold] = useState(String(DEFAULT_THRESHOLD_SECONDS));
  const [lines, setLines] = useState('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    try {
      await onSubmit({
        stopId: Number(stopId),
        customLabel: customLabel.trim(),
        delayThresholdSeconds: Number(threshold),
        filteredLines: parseLines(lines),
        lat: fixedStop?.lat,
        lon: fixedStop?.lon,
      });
      if (!fixedStop) {
        setStopId('');
        setCustomLabel('');
        setLines('');
      }
    } catch {
      return;
    }
  };

  const inputClass = 'w-full rounded-md border border-slate-300 px-2 py-1 text-sm focus:border-sky-500 focus:outline-none';

  return (
    <form
      onSubmit={handleSubmit}
      aria-label="Dodaj punkt przesiadkowy"
      className={compact ? 'grid gap-1.5' : 'grid gap-2 sm:grid-cols-2 lg:grid-cols-[8rem_1fr_8rem_1fr_auto]'}
    >
      {!fixedStop && (
        <input
          type="number"
          min={1}
          value={stopId}
          onChange={(event) => setStopId(event.target.value)}
          placeholder="ID przystanku, np. 2019"
          aria-label="ID przystanku"
          required
          className={inputClass}
        />
      )}
      <input
        value={customLabel}
        onChange={(event) => setCustomLabel(event.target.value)}
        placeholder="Własna nazwa, np. Powrót z Wydziału ETI"
        aria-label="Własna nazwa punktu"
        required
        maxLength={100}
        className={inputClass}
      />
      <input
        type="number"
        min={0}
        max={3600}
        value={threshold}
        onChange={(event) => setThreshold(event.target.value)}
        placeholder="Próg alertu [s]"
        aria-label="Próg alertu w sekundach"
        required
        className={inputClass}
      />
      <input
        value={lines}
        onChange={(event) => setLines(event.target.value)}
        placeholder="Linie, np. 199, 149, 6"
        aria-label="Filtrowane linie"
        className={inputClass}
      />
      <button
        type="submit"
        disabled={isSaving}
        className="rounded-md bg-ztm-500 px-3 py-1 text-sm font-semibold text-white hover:bg-ztm-600 disabled:opacity-50"
      >
        {isSaving ? 'Dodawanie…' : 'Dodaj punkt'}
      </button>
      {errorMessage && <p className="text-sm text-red-700 sm:col-span-full">{errorMessage}</p>}
    </form>
  );
}
