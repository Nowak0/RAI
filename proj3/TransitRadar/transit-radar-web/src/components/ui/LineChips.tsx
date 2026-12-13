interface LineChipsProps {
  lines: string[];
  emptyLabel?: string;
}

export function LineChips({ lines, emptyLabel = 'wszystkie linie' }: LineChipsProps) {
  if (lines.length === 0) {
    return <span className="text-xs text-slate-500">{emptyLabel}</span>;
  }

  return (
    <ul className="flex flex-wrap gap-1" aria-label="Obserwowane linie">
      {lines.map((line) => (
        <li key={line} className="rounded bg-slate-800 px-1.5 py-0.5 text-xs font-bold text-white">
          {line}
        </li>
      ))}
    </ul>
  );
}
