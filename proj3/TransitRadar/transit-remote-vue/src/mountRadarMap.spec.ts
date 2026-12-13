import { defineComponent, h } from 'vue';
import { afterEach, describe, expect, it, vi } from 'vitest';

vi.mock('./components/RadarMapWidget.vue', async () => {
  const { useBridgeStore } = await import('./stores/bridgeStore');
  return {
    default: defineComponent({
      setup() {
        const bridge = useBridgeStore();
        return () =>
          h('div', { 'data-testid': 'widget-stub' }, `${bridge.jwtToken ?? 'anon'}|${bridge.watchedStopIds.join(',')}`);
      },
    }),
  };
});

import { REMOTE_STYLE_ATTRIBUTE, mountRadarMap } from './mountRadarMap';

const flush = () => new Promise((resolve) => setTimeout(resolve, 0));

describe('mountRadarMap – adapter montujący mikrofrontendu', () => {
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('montuje aplikację Vue w fizycznym węźle DOM hosta wraz z izolowanymi stylami', () => {
    const container = document.createElement('div');
    document.body.append(container);

    mountRadarMap(container, { apiBaseUrl: 'http://api', jwtToken: 'token-1', watchedStopIds: [2019] });

    expect(container.querySelectorAll(`style[${REMOTE_STYLE_ATTRIBUTE}]`)).toHaveLength(1);
    expect(container.firstElementChild?.tagName).toBe('STYLE');
    expect(container.querySelector('[data-testid="widget-stub"]')?.textContent).toBe('token-1|2019');
  });

  it('aktualizuje stan przez update() bez ponownego montowania i sprząta po unmount()', async () => {
    const container = document.createElement('div');
    document.body.append(container);
    const handle = mountRadarMap(container, { apiBaseUrl: 'http://api', jwtToken: null });
    const widget = container.querySelector('[data-testid="widget-stub"]');

    handle.update({ apiBaseUrl: 'http://api', jwtToken: 'token-2', watchedStopIds: [1475, 2019] });
    await flush();

    expect(container.querySelector('[data-testid="widget-stub"]')).toBe(widget);
    expect(widget?.textContent).toBe('token-2|1475,2019');

    handle.unmount();
    handle.update({ apiBaseUrl: 'http://api', jwtToken: 'ignored' });

    expect(container.childElementCount).toBe(0);
  });
});
