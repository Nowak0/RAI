import { expect, test } from '@playwright/test';
import { RadarPage } from './pages/RadarPage';

const PASSWORD = 'E2eHaslo123!';

test.describe('TransitRadar – scenariusze użytkownika', () => {
  test('użytkownik rejestruje się, loguje i dodaje obserwowany przystanek widoczny w tabeli', async ({ page }) => {
    const radar = new RadarPage(page);
    const login = `e2e_${Date.now()}`;

    await radar.registerAndLogin(login, PASSWORD);

    await expect(page).toHaveURL(/\/my-watchpoints$/);
    await expect(radar.currentUser).toContainText(login);

    await radar.addWatchpoint({ stopId: 2019, label: 'E2E Powrót z ETI', thresholdSeconds: 120, lines: '6, 12' });

    const card = radar.watchpointCard('E2E Powrót z ETI');
    await expect(card).toBeVisible();
    await expect(card).toContainText('Miszewskiego');
    await expect(card).toContainText('słupek 2019');
    await expect(card.getByRole('list', { name: 'Obserwowane linie' })).toHaveText(['6', '12'].join(''));
    await expect(radar.departuresTableOf('E2E Powrót z ETI')).toBeVisible();
    await expect(radar.departuresTableOf('E2E Powrót z ETI').getByRole('columnheader', { name: /Opóźnienie/ })).toBeVisible();
  });

  test('ponowne dodanie tego samego przystanku zwraca czytelny błąd 409', async ({ page }) => {
    const radar = new RadarPage(page);

    await radar.registerAndLogin(`e2e_dup_${Date.now()}`, PASSWORD);
    await radar.addWatchpoint({ stopId: 2019, label: 'Pierwszy', thresholdSeconds: 60 });
    await expect(radar.watchpointCard('Pierwszy')).toBeVisible();

    await radar.addWatchpoint({ stopId: 2019, label: 'Duplikat', thresholdSeconds: 60 });

    await expect(page.getByText('Przystanek 2019 jest już na liście obserwowanych.')).toBeVisible();
    await expect(radar.watchpointCards).toHaveCount(1);
  });

  test('chroniona trasa /my-watchpoints przekierowuje niezalogowanego użytkownika na /login', async ({ page }) => {
    const radar = new RadarPage(page);

    await radar.gotoMyWatchpoints();

    await expect(page).toHaveURL(/\/login$/);
    await expect(radar.loginButton).toBeVisible();
  });

  test('radar ładuje wycinek BBox i wstrzymuje zapytania po oddaleniu poniżej zoomu 14', async ({ page }) => {
    const radar = new RadarPage(page);
    const viewportRequests: string[] = [];
    page.on('request', (request) => {
      if (request.url().includes('/api/ztm/viewport')) {
        viewportRequests.push(request.url());
      }
    });

    const firstViewportResponse = page.waitForResponse(
      (response) => response.url().includes('/api/ztm/viewport') && response.ok(),
    );
    await radar.gotoRadar();
    await expect(radar.map).toBeVisible();
    await expect(radar.map).toHaveAttribute('data-mfe', 'transit_remote_vue');
    const viewport = await (await firstViewportResponse).json();
    expect(viewport.stops.length).toBeGreaterThan(0);
    await expect(radar.mapStatus).toContainText(`${viewport.stops.length} przystanków`);
    expect(viewportRequests.length).toBeGreaterThan(0);
    expect(viewportRequests[0]).toMatch(/minLat=.*maxLat=.*minLon=.*maxLon=/);

    await radar.zoomOut(2);

    await expect(radar.zoomCutoffAlert).toBeVisible();
    await expect(radar.zoomCutoffAlert).toContainText('przybliż ją do widoku dzielnicy');
    await expect(radar.mapStatus).toHaveText('Zapytania wstrzymane');

    const requestsAtCutoff = viewportRequests.length;
    await radar.zoomOut(1);
    await page.waitForTimeout(1000);
    expect(viewportRequests.length).toBe(requestsAtCutoff);

    await radar.zoomIn(3);
    await expect(radar.zoomCutoffAlert).toBeHidden();
    await expect(radar.mapStatus).toContainText(/[1-9]\d* przystanków/);
  });

  test('host React pokazuje mapę zapasową, gdy mikrofrontend Vue jest niedostępny', async ({ page }) => {
    const radar = new RadarPage(page);
    await radar.blockRadarRemote();

    await radar.gotoRadar();

    await expect(radar.map).toBeVisible();
    await expect(radar.map).not.toHaveAttribute('data-mfe', 'transit_remote_vue');
    await expect(radar.mapHost).toHaveCount(0);
    await expect(radar.mapStatus).toContainText(/[1-9]\d* przystanków/);
  });
});
