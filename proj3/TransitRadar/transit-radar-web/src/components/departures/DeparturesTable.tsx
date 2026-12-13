import { useMemo, useState } from 'react';
import {
  flexRender,
  getCoreRowModel,
  getFilteredRowModel,
  getSortedRowModel,
  useReactTable,
  type ColumnDef,
  type FilterFn,
  type SortingState,
} from '@tanstack/react-table';
import type { Departure } from '../../types/transit';
import { formatClock, formatDelay } from '../../utils/format';
import { DepartureRow } from './DepartureRow';

interface DeparturesTableProps {
  departures: Departure[];
  thresholdSeconds?: number | null;
  trackedVehicleId?: number | null;
  onSelectDeparture?: (departure: Departure) => void;
  caption?: string;
  emptyMessage?: string;
}

const timeValue = (iso: string | null) => (iso ? new Date(iso).getTime() : Number.MAX_SAFE_INTEGER);

const lineOrHeadsignFilter: FilterFn<Departure> = (row, _columnId, filterValue: string) => {
  const needle = filterValue.trim().toLowerCase();
  if (!needle) {
    return true;
  }
  const { routeShortName, headsign, vehicleCode } = row.original;
  return [routeShortName, headsign, vehicleCode ?? ''].some((value) => value.toLowerCase().includes(needle));
};

function delayClassName(delay: number | null): string {
  if (delay === null) {
    return 'text-slate-400';
  }
  if (delay > 60) {
    return 'text-red-600';
  }
  if (delay < -60) {
    return 'text-emerald-600';
  }
  return 'text-slate-700';
}

export function DeparturesTable({
  departures,
  thresholdSeconds,
  trackedVehicleId,
  onSelectDeparture,
  caption = 'Tablica odjazdów',
  emptyMessage = 'Brak nadjeżdżających kursów.',
}: DeparturesTableProps) {
  const [sorting, setSorting] = useState<SortingState>([{ id: 'estimatedTime', desc: false }]);
  const [globalFilter, setGlobalFilter] = useState('');

  const columns = useMemo<ColumnDef<Departure>[]>(
    () => [
      {
        accessorKey: 'routeShortName',
        header: 'Linia',
        cell: ({ getValue }) => (
          <span className="inline-block min-w-8 rounded bg-slate-800 px-1.5 py-0.5 text-center text-xs font-bold text-white">
            {getValue<string>()}
          </span>
        ),
        sortingFn: 'alphanumeric',
      },
      { accessorKey: 'headsign', header: 'Kierunek' },
      {
        id: 'theoreticalTime',
        header: 'Rozkład',
        accessorFn: (row) => timeValue(row.theoreticalTime),
        cell: ({ row }) => formatClock(row.original.theoreticalTime),
      },
      {
        id: 'estimatedTime',
        header: 'Prognoza',
        accessorFn: (row) => timeValue(row.estimatedTime ?? row.theoreticalTime),
        cell: ({ row }) => <span className="font-medium">{formatClock(row.original.estimatedTime)}</span>,
      },
      {
        id: 'delayInSeconds',
        header: 'Opóźnienie',
        accessorFn: (row) => row.delayInSeconds ?? 0,
        sortDescFirst: true,
        cell: ({ row }) => (
          <span className={`tabular-nums ${delayClassName(row.original.delayInSeconds)}`}>
            {formatDelay(row.original.delayInSeconds)}
          </span>
        ),
      },
      {
        accessorKey: 'vehicleCode',
        header: 'Pojazd',
        enableSorting: false,
        cell: ({ row }) =>
          row.original.vehicleId !== null ? (
            <span className="text-xs text-slate-500">#{row.original.vehicleCode ?? row.original.vehicleId}</span>
          ) : (
            <span className="text-xs text-slate-400">—</span>
          ),
      },
    ],
    [],
  );

  const table = useReactTable({
    data: departures,
    columns,
    state: { sorting, globalFilter },
    onSortingChange: setSorting,
    onGlobalFilterChange: setGlobalFilter,
    globalFilterFn: lineOrHeadsignFilter,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
    getFilteredRowModel: getFilteredRowModel(),
  });

  const rows = table.getRowModel().rows;

  return (
    <div className="space-y-2">
      <input
        type="search"
        value={globalFilter}
        onChange={(event) => setGlobalFilter(event.target.value)}
        placeholder="Filtruj po linii, kierunku lub pojeździe"
        aria-label="Filtruj odjazdy"
        className="w-full rounded-md border border-slate-300 px-2 py-1 text-sm focus:border-sky-500 focus:outline-none"
      />
      <div className="overflow-x-auto">
        <table className="w-full border-collapse text-left">
          <caption className="sr-only">{caption}</caption>
          <thead>
            {table.getHeaderGroups().map((headerGroup) => (
              <tr key={headerGroup.id} className="border-b border-slate-200 text-xs uppercase tracking-wide text-slate-500">
                {headerGroup.headers.map((header) => {
                  const sorted = header.column.getIsSorted();
                  const canSort = header.column.getCanSort();
                  return (
                    <th
                      key={header.id}
                      scope="col"
                      aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : 'none'}
                      className="px-2 py-1.5 font-medium"
                    >
                      {canSort ? (
                        <button
                          type="button"
                          onClick={header.column.getToggleSortingHandler()}
                          className="inline-flex items-center gap-1 uppercase hover:text-slate-900"
                        >
                          {flexRender(header.column.columnDef.header, header.getContext())}
                          <span aria-hidden="true">{sorted === 'asc' ? '▲' : sorted === 'desc' ? '▼' : '↕'}</span>
                        </button>
                      ) : (
                        flexRender(header.column.columnDef.header, header.getContext())
                      )}
                    </th>
                  );
                })}
              </tr>
            ))}
          </thead>
          <tbody>
            {rows.map((row) => (
              <DepartureRow
                key={row.id}
                row={row}
                thresholdSeconds={thresholdSeconds}
                isTracked={trackedVehicleId != null && row.original.vehicleId === trackedVehicleId}
                onSelect={onSelectDeparture}
              />
            ))}
          </tbody>
        </table>
      </div>
      {rows.length === 0 && <p className="py-2 text-center text-sm text-slate-500">{emptyMessage}</p>}
      {onSelectDeparture && rows.length > 0 && (
        <p className="text-xs text-slate-400">Kliknij kurs, aby śledzić pojazd na mapie.</p>
      )}
    </div>
  );
}
