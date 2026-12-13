import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { makeDeparture } from '../../test/fixtures';
import { DeparturesTable } from './DeparturesTable';

const departures = [
  makeDeparture({ id: '1', routeShortName: '199', headsign: 'Plac Solidarności', delayInSeconds: 30, vehicleId: 1 }),
  makeDeparture({ id: '2', routeShortName: '6', headsign: 'Jelitkowo', delayInSeconds: 420, vehicleId: 2 }),
  makeDeparture({ id: '3', routeShortName: '12', headsign: 'Zaspa', delayInSeconds: -90, vehicleId: null }),
];

const routeOrder = () => screen.getAllByTestId('departure-row').map((row) => row.querySelector('td')?.textContent);

describe('DeparturesTable', () => {
  it('sortuje malejąco po opóźnieniu po kliknięciu nagłówka', async () => {
    const user = userEvent.setup();
    render(<DeparturesTable departures={departures} />);

    await user.click(screen.getByRole('button', { name: /Opóźnienie/ }));

    expect(screen.getByRole('columnheader', { name: /Opóźnienie/ })).toHaveAttribute('aria-sort', 'descending');
    expect(routeOrder()).toEqual(['6', '199', '12']);
  });

  it('filtruje tekstowo po kierunku i numerze linii', async () => {
    const user = userEvent.setup();
    render(<DeparturesTable departures={departures} />);

    await user.type(screen.getByRole('searchbox', { name: 'Filtruj odjazdy' }), 'jelit');
    expect(routeOrder()).toEqual(['6']);

    await user.clear(screen.getByRole('searchbox', { name: 'Filtruj odjazdy' }));
    await user.type(screen.getByRole('searchbox', { name: 'Filtruj odjazdy' }), '199');
    expect(routeOrder()).toEqual(['199']);
  });

  it('wyróżnia przez callback ref tylko kursy ponad progiem i zdejmuje wyróżnienie po zmianie progu', () => {
    const { rerender } = render(<DeparturesTable departures={departures} thresholdSeconds={300} />);

    const flagged = () => screen.getAllByTestId('departure-row').filter((row) => row.dataset.delayAlert === 'true');
    expect(flagged().map((row) => row.querySelector('td')?.textContent)).toEqual(['6']);

    rerender(<DeparturesTable departures={departures} thresholdSeconds={600} />);
    expect(flagged()).toHaveLength(0);
    expect(screen.getAllByTestId('departure-row').some((row) => row.classList.contains('bg-red-50'))).toBe(false);
  });

  it('przekazuje kliknięty kurs w górę tylko gdy pojazd ma identyfikator GPS', async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    render(<DeparturesTable departures={departures} onSelectDeparture={onSelect} />);

    await user.click(screen.getByText('Jelitkowo'));
    await user.click(screen.getByText('Zaspa'));

    expect(onSelect).toHaveBeenCalledTimes(1);
    expect(onSelect).toHaveBeenCalledWith(expect.objectContaining({ vehicleId: 2, routeShortName: '6' }));
  });
});
