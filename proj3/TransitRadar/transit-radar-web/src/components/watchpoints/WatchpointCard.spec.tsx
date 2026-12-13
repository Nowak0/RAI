import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { makeWatchpoint } from '../../test/fixtures';
import { DeparturesTable } from '../departures/DeparturesTable';
import { WatchpointCard } from './WatchpointCard';

describe('WatchpointCard.tsx', () => {
  it('wyświetla etykietę, nazwę przystanku, próg, linie i najbliższy estymowany odjazd', () => {
    render(<WatchpointCard watchpoint={makeWatchpoint()} onEdit={vi.fn()} onDelete={vi.fn()} />);

    expect(screen.getByRole('heading', { name: 'Powrót z Wydziału ETI' })).toBeInTheDocument();
    expect(screen.getByText('Miszewskiego')).toBeInTheDocument();
    expect(screen.getByText(/słupek 2019/)).toBeInTheDocument();
    expect(screen.getByText(/próg alertu 180 s/)).toBeInTheDocument();
    const lines = within(screen.getByRole('list', { name: 'Obserwowane linie' })).getAllByRole('listitem');
    expect(lines.map((line) => line.textContent)).toEqual(['6', '12']);
    expect(screen.getByTestId('next-departure')).toHaveTextContent(/12.*Zaspa.*za 4 min/);
  });

  it('pokazuje ostrzeżenie o przekroczonym progu opóźnienia', () => {
    render(<WatchpointCard watchpoint={makeWatchpoint({ alertCount: 2 })} onEdit={vi.fn()} onDelete={vi.fn()} />);

    expect(screen.getByRole('alert')).toHaveTextContent('2 kursy przekraczają Twój próg opóźnienia');
  });

  it('nie pokazuje ostrzeżenia, gdy żaden kurs nie przekracza progu, i informuje o braku danych ZTM', () => {
    render(
      <WatchpointCard
        watchpoint={makeWatchpoint({ alertCount: 0, isLiveDataAvailable: false, departures: [] })}
        onEdit={vi.fn()}
        onDelete={vi.fn()}
      />,
    );

    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.getByText('Dane na żywo z ZTM są chwilowo niedostępne.')).toBeInTheDocument();
  });

  it('emituje zdarzenia edycji i usunięcia z identyfikatorem punktu', async () => {
    const user = userEvent.setup();
    const onEdit = vi.fn();
    const onDelete = vi.fn();
    render(<WatchpointCard watchpoint={makeWatchpoint()} onEdit={onEdit} onDelete={onDelete} />);

    await user.click(screen.getByRole('button', { name: 'Edytuj' }));
    await user.click(screen.getByRole('button', { name: 'Usuń' }));

    expect(onEdit).toHaveBeenCalledWith('wp-1');
    expect(onDelete).toHaveBeenCalledWith('wp-1');
  });

  it('blokuje przyciski podczas trwającej operacji', () => {
    render(<WatchpointCard watchpoint={makeWatchpoint()} onEdit={vi.fn()} onDelete={vi.fn()} isBusy />);

    expect(screen.getByRole('button', { name: 'Edytuj' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Usuń' })).toBeDisabled();
  });

  it('renderuje projektowaną treść (children) – tabelę odjazdów z wyróżnieniem kursu ponad progiem', () => {
    const watchpoint = makeWatchpoint();
    render(
      <WatchpointCard watchpoint={watchpoint} onEdit={vi.fn()} onDelete={vi.fn()}>
        <DeparturesTable departures={watchpoint.departures} thresholdSeconds={watchpoint.delayThresholdSeconds} />
      </WatchpointCard>,
    );

    const rows = screen.getAllByTestId('departure-row');
    expect(rows).toHaveLength(2);
    const delayedRow = rows.find((row) => row.textContent?.includes('Jelitkowo'));
    const onTimeRow = rows.find((row) => row.textContent?.includes('Zaspa'));
    expect(delayedRow).toHaveAttribute('data-delay-alert', 'true');
    expect(delayedRow).toHaveClass('bg-red-50');
    expect(onTimeRow).not.toHaveAttribute('data-delay-alert');
  });
});
