import { federation } from '@module-federation/vite';
import vue from '@vitejs/plugin-vue';
import { defineConfig } from 'vitest/config';

const REMOTE_PORT = 5001;
const isVitest = Boolean(process.env.VITEST);

export default defineConfig({
  plugins: [
    vue(),
    ...(isVitest
      ? []
      : [
          federation({
            name: 'transit_remote_vue',
            filename: 'remoteEntry.js',
            exposes: {
              './mountRadarMap': './src/mountRadarMap.ts',
            },
            dts: false,
          }),
        ]),
  ],
  build: {
    target: 'esnext',
  },
  server: {
    port: REMOTE_PORT,
    strictPort: true,
    cors: true,
  },
  preview: {
    port: REMOTE_PORT,
    strictPort: true,
    cors: true,
  },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.spec.ts'],
    css: false,
  },
});
