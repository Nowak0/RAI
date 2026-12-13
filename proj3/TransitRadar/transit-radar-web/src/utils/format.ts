const clockFormatter = new Intl.DateTimeFormat('pl-PL', { hour: '2-digit', minute: '2-digit' });

export function formatClock(iso: string | null | undefined): string {
  if (!iso) {
    return '—';
  }
  const date = new Date(iso);
  return Number.isNaN(date.getTime()) ? '—' : clockFormatter.format(date);
}

export function formatDelay(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined) {
    return 'brak danych';
  }
  if (Math.abs(seconds) < 30) {
    return 'na czas';
  }
  const sign = seconds > 0 ? '+' : '−';
  const absolute = Math.abs(seconds);
  const minutes = Math.floor(absolute / 60);
  const rest = absolute % 60;
  return minutes > 0 ? `${sign}${minutes} min ${rest} s` : `${sign}${rest} s`;
}

export function minutesUntil(iso: string | null | undefined, now: Date = new Date()): number | null {
  if (!iso) {
    return null;
  }
  const target = new Date(iso).getTime();
  return Number.isNaN(target) ? null : Math.max(0, Math.round((target - now.getTime()) / 60000));
}

export function parseLines(raw: string): string[] {
  return Array.from(
    new Set(
      raw
        .split(/[,;\s]+/)
        .map((line) => line.trim().toUpperCase())
        .filter(Boolean),
    ),
  );
}

export function compassDirection(degrees: number): string {
  const names = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
  return names[Math.round((((degrees % 360) + 360) % 360) / 45) % 8];
}

export function pluralPl(count: number, one: string, few: string, many: string): string {
  if (count === 1) {
    return one;
  }
  const lastDigit = count % 10;
  const lastTwoDigits = count % 100;
  return lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14) ? few : many;
}
