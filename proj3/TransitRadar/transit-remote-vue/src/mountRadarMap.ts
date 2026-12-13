import { createApp, type App as VueApp } from 'vue';
import { createPinia } from 'pinia';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import leafletCss from 'leaflet/dist/leaflet.css?inline';
import widgetCss from './widget.css?inline';
import RadarMapWidget from './components/RadarMapWidget.vue';
import { radarDirectivesPlugin } from './directives/vDelayBadge';
import { useBridgeStore } from './stores/bridgeStore';
import type { RadarBridgeProps, RadarMapHandle } from './bridge/types';

export type { RadarBridgeProps, RadarMapHandle, RemoteStop, MapFocusTarget } from './bridge/types';

export const REMOTE_STYLE_ATTRIBUTE = 'data-transit-remote-style';

export function mountRadarMap(container: HTMLElement, initialProps: RadarBridgeProps): RadarMapHandle {
  const style = document.createElement('style');
  style.setAttribute(REMOTE_STYLE_ATTRIBUTE, '');
  style.textContent = `${leafletCss}\n${widgetCss}`;

  const root = document.createElement('div');
  root.className = 'tr-remote-root';
  container.append(style, root);

  const pinia = createPinia();
  const queryClient = new QueryClient({
    defaultOptions: { queries: { refetchOnWindowFocus: false, staleTime: 15_000, retry: 1 } },
  });

  let app: VueApp | null = createApp(RadarMapWidget);
  app.use(pinia);
  app.use(VueQueryPlugin, { queryClient });
  app.use(radarDirectivesPlugin);

  const bridge = useBridgeStore(pinia);
  bridge.apply(initialProps);

  app.mount(root);

  return {
    update(nextProps) {
      if (app) {
        bridge.apply(nextProps);
      }
    },
    unmount() {
      if (!app) {
        return;
      }
      app.unmount();
      app = null;
      queryClient.clear();
      root.remove();
      style.remove();
    },
  };
}
