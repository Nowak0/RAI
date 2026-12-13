import { render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useAuthStore } from '../stores/authStore';
import type { RadarBridgeProps, RadarMapHandle } from './radarBridge';
import { VueRadarHost } from './VueRadarHost';

const loadRadarRemote = vi.hoisted(() => vi.fn());

vi.mock('./loadRadarRemote', () => ({ loadRadarRemote }));

function mockRemote() {
  const handle: RadarMapHandle = { update: vi.fn(), unmount: vi.fn() };
  const mountRadarMap = vi.fn((container: HTMLElement, props: RadarBridgeProps) => {
    container.dataset.mountedWith = props.jwtToken ?? 'anon';
    return handle;
  });
  loadRadarRemote.mockResolvedValue({ mountRadarMap });
  return { handle, mountRadarMap };
}

describe('VueRadarHost – most React 19 ⇄ mikrofrontend Vue', () => {
  afterEach(() => {
    loadRadarRemote.mockReset();
    useAuthStore.getState().logout();
  });

  it('montuje remote na fizycznym węźle DOM i przekazuje token JWT z Zustand', async () => {
    useAuthStore.getState().setAuth('jwt-123', { id: 'u1', login: 'student' });
    const { mountRadarMap } = mockRemote();

    render(<VueRadarHost watchedStopIds={[2019]} fallback={<p>mapa React</p>} />);

    await waitFor(() => expect(screen.getByTestId('mfe-radar-host')).toHaveAttribute('data-mfe-status', 'ready'));
    const [container, props] = mountRadarMap.mock.calls[0];
    expect(container).toBeInstanceOf(HTMLDivElement);
    expect(props).toMatchObject({ jwtToken: 'jwt-123', isAuthenticated: true, watchedStopIds: [2019] });
  });

  it('przekazuje nowe propsy przez update() i odmontowuje remote przy odmontowaniu hosta', async () => {
    const { handle, mountRadarMap } = mockRemote();
    const { rerender, unmount } = render(<VueRadarHost focusedVehicleId={null} fallback={null} />);
    await waitFor(() => expect(mountRadarMap).toHaveBeenCalledTimes(1));

    rerender(<VueRadarHost focusedVehicleId={489} fallback={null} />);

    expect(handle.update).toHaveBeenLastCalledWith(expect.objectContaining({ focusedVehicleId: 489 }));
    expect(mountRadarMap).toHaveBeenCalledTimes(1);

    unmount();
    expect(handle.unmount).toHaveBeenCalledTimes(1);
  });

  it('pokazuje mapę zapasową, gdy remoteEntry.js jest niedostępny', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => undefined);
    loadRadarRemote.mockRejectedValue(new Error('Failed to fetch remoteEntry.js'));

    render(<VueRadarHost fallback={<p>mapa React</p>} />);

    expect(await screen.findByText('mapa React')).toBeInTheDocument();
    expect(screen.queryByTestId('mfe-radar-host')).not.toBeInTheDocument();
  });
});
