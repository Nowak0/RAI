import { flexRender, type Row } from '@tanstack/react-table';
import { useDelayHighlightRef } from '../../hooks/useDelayHighlightRef';
import type { Departure } from '../../types/transit';

interface DepartureRowProps {
  row: Row<Departure>;
  thresholdSeconds?: number | null;
  isTracked: boolean;
  onSelect?: (departure: Departure) => void;
}

export function DepartureRow({ row, thresholdSeconds, isTracked, onSelect }: DepartureRowProps) {
  const departure = row.original;
  const highlightRef = useDelayHighlightRef<HTMLTableRowElement>(departure.delayInSeconds, thresholdSeconds);
  const canTrack = Boolean(onSelect) && departure.vehicleId !== null;

  return (
    <tr
      ref={highlightRef}
      data-testid="departure-row"
      onClick={canTrack ? () => onSelect?.(departure) : undefined}
      className={`border-b border-slate-100 text-sm transition-colors ${
        canTrack ? 'cursor-pointer hover:bg-sky-50' : ''
      } ${isTracked ? 'outline-2 -outline-offset-2 outline-sky-500' : ''}`}
    >
      {row.getVisibleCells().map((cell) => (
        <td key={cell.id} className="px-2 py-1.5 align-middle">
          {flexRender(cell.column.columnDef.cell, cell.getContext())}
        </td>
      ))}
    </tr>
  );
}
