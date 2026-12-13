import { useState, type FormEvent } from 'react';
import type { WatchpointFormValues } from '../../types/transit';
import { parseLines } from '../../utils/format';

interface WatchpointEditFormProps {
  initialValues: WatchpointFormValues;
  onSubmit: (values: WatchpointFormValues) => void;
  onCancel: () => void;
  isSaving?: boolean;
  errorMessage?: string | null;
}

export function WatchpointEditForm({ initialValues, onSubmit, onCancel, isSaving = false, errorMessage }: WatchpointEditFormProps) {
  const [customLabel, setCustomLabel] = useState(initialValues.customLabel);
  const [threshold, setThreshold] = useState(String(initialValues.delayThresholdSeconds));
  const [lines, setLines] = useState(initialValues.filteredLines.join(', '));

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({
      customLabel: customLabel.trim(),
      delayThresholdSeconds: Number(threshold),
      filteredLines: parseLines(lines),
    });
  };

  return (
    <form onSubmit={handleSubmit} aria-label="Edycja punktu przesiadkowego" className="grid gap-2 sm:grid-cols-3">
      <label className="text-xs text-slate-600 sm:col-span-3">
        Etykieta
        <input
          value={customLabel}
          onChange={(event) => setCustomLabel(event.target.value)}
          required
          maxLength={100}
          className="mt-0.5 w-full rounded-md border border-slate-300 px-2 py-1 text-sm"
        />
      </label>
      <label className="text-xs text-slate-600">
        Próg alertu [s]
        <input
          type="number"
          min={0}
          max={3600}
          value={threshold}
          onChange={(event) => setThreshold(event.target.value)}
          required
          className="mt-0.5 w-full rounded-md border border-slate-300 px-2 py-1 text-sm"
        />
      </label>
      <label className="text-xs text-slate-600 sm:col-span-2">
        Linie (puste = wszystkie)
        <input
          value={lines}
          onChange={(event) => setLines(event.target.value)}
          placeholder="np. 199, 149, 6"
          className="mt-0.5 w-full rounded-md border border-slate-300 px-2 py-1 text-sm"
        />
      </label>
      {errorMessage && <p className="text-sm text-red-700 sm:col-span-3">{errorMessage}</p>}
      <div className="flex gap-2 sm:col-span-3">
        <button
          type="submit"
          disabled={isSaving}
          className="rounded-md bg-sky-600 px-3 py-1 text-sm font-medium text-white hover:bg-sky-700 disabled:opacity-50"
        >
          {isSaving ? 'Zapisywanie…' : 'Zapisz zmiany'}
        </button>
        <button type="button" onClick={onCancel} className="rounded-md px-3 py-1 text-sm text-slate-600 hover:bg-slate-100">
          Anuluj
        </button>
      </div>
    </form>
  );
}
