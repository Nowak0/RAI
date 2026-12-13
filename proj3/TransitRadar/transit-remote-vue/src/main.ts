import { mountRadarMap } from './mountRadarMap';

const container = document.getElementById('app');

if (!container) {
  throw new Error('Nie znaleziono elementu #app');
}

const status = document.getElementById('standalone-status');

mountRadarMap(container, {
  apiBaseUrl: import.meta.env.VITE_API_URL || 'https://localhost:7081',
  jwtToken: null,
  onStopSelect: (stop) => {
    if (status) {
      status.textContent = `onStopSelect → ${stop.stopName} (#${stop.stopId})`;
    }
  },
});
