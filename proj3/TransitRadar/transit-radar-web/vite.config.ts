import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react-swc';
import tailwindcss from '@tailwindcss/vite';
import { loadEnv } from 'vite';
import { defineConfig } from 'vitest/config';

const DEFAULT_RADAR_REMOTE_ENTRY = 'http://localhost:5001/remoteEntry.js';

export default defineConfig(({ mode }) => {
  const env = { ...loadEnv(mode, process.cwd(), 'VITE_'), ...process.env };
  const isVitest = Boolean(process.env.VITEST);
  const radarRemoteEntry = env.VITE_RADAR_REMOTE_ENTRY || DEFAULT_RADAR_REMOTE_ENTRY;

  return {
    plugins: [
      react(),
      tailwindcss(),
      ...(isVitest
        ? []
        : [
            federation({
              name: 'transit_host_react',
              remotes: {
                transit_remote_vue: {
                  type: 'module',
                  name: 'transit_remote_vue',
                  entry: radarRemoteEntry,
                  entryGlobalName: 'transit_remote_vue',
                  shareScope: 'default',
                },
              },
              shared: {},
              dts: false,
            }),
          ]),
    ],
    build: {
      target: 'esnext',
    },
    server: {
      port: 5173,
      strictPort: true,
    },
    preview: {
      port: 5173,
      strictPort: true,
    },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: './src/test/setup.ts',
      include: ['src/**/*.{spec,test}.{ts,tsx}'],
      css: false,
    },
  };
});
