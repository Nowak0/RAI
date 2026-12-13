import type { Locator, Page } from '@playwright/test';

export interface NewWatchpoint {
  stopId: number;
  label: string;
  thresholdSeconds: number;
  lines?: string;
}

export class RadarPage {
  readonly page: Page;

  readonly loginInput: Locator;
  readonly passwordInput: Locator;
  readonly loginButton: Locator;
  readonly registerButton: Locator;
  readonly authStatus: Locator;
  readonly authError: Locator;
  readonly currentUser: Locator;
  readonly logoutButton: Locator;

  readonly radarNavLink: Locator;
  readonly myWatchpointsNavLink: Locator;

  readonly stopIdInput: Locator;
  readonly labelInput: Locator;
  readonly thresholdInput: Locator;
  readonly linesInput: Locator;
  readonly addWatchpointButton: Locator;
  readonly watchpointCards: Locator;

  readonly map: Locator;
  readonly mapStatus: Locator;
  readonly zoomOutButton: Locator;
  readonly zoomInButton: Locator;
  readonly zoomCutoffAlert: Locator;
  readonly mapHost: Locator;

  constructor(page: Page) {
    this.page = page;

    this.loginInput = page.getByPlaceholder('Login');
    this.passwordInput = page.getByPlaceholder('Hasło');
    this.loginButton = page.getByRole('button', { name: 'Zaloguj', exact: true });
    this.registerButton = page.getByRole('button', { name: 'Zarejestruj' });
    this.authStatus = page.getByRole('status');
    this.authError = page.getByRole('alert');
    this.currentUser = page.getByTestId('current-user');
    this.logoutButton = page.getByRole('button', { name: 'Wyloguj' });

    const nav = page.getByRole('navigation', { name: 'Nawigacja główna' });
    this.radarNavLink = nav.getByRole('link', { name: 'Radar' });
    this.myWatchpointsNavLink = nav.getByRole('link', { name: 'Moje punkty' });

    this.stopIdInput = page.getByPlaceholder('ID przystanku, np. 2019');
    this.labelInput = page.getByPlaceholder('Własna nazwa, np. Powrót z Wydziału ETI');
    this.thresholdInput = page.getByPlaceholder('Próg alertu [s]');
    this.linesInput = page.getByPlaceholder('Linie, np. 199, 149, 6');
    this.addWatchpointButton = page.getByRole('button', { name: 'Dodaj punkt' });
    this.watchpointCards = page.getByTestId('watchpoint-card');

    this.map = page.getByTestId('radar-map');
    this.mapStatus = page.getByTestId('map-status');
    this.zoomOutButton = page.getByRole('button', { name: 'Zoom out' });
    this.zoomInButton = page.getByRole('button', { name: 'Zoom in' });
    this.zoomCutoffAlert = page.getByRole('alert').filter({ hasText: 'Mapa jest zbyt oddalona' });
    this.mapHost = page.getByTestId('mfe-radar-host');
  }

  async gotoLogin() {
    await this.page.goto('/login');
  }

  async gotoRadar() {
    await this.page.goto('/radar');
  }

  async blockRadarRemote() {
    await this.page.route('**/remoteEntry.js', (route) => route.abort());
  }

  async gotoMyWatchpoints() {
    await this.page.goto('/my-watchpoints');
  }

  async fillCredentials(login: string, password: string) {
    await this.loginInput.fill(login);
    await this.passwordInput.fill(password);
  }

  async register(login: string, password: string) {
    await this.fillCredentials(login, password);
    await this.registerButton.click();
  }

  async login(login: string, password: string) {
    await this.fillCredentials(login, password);
    await this.loginButton.click();
  }

  async registerAndLogin(login: string, password: string) {
    await this.gotoLogin();
    await this.register(login, password);
    await this.authStatus.filter({ hasText: 'zostało utworzone' }).waitFor();
    await this.loginButton.click();
  }

  async addWatchpoint({ stopId, label, thresholdSeconds, lines = '' }: NewWatchpoint) {
    await this.stopIdInput.fill(String(stopId));
    await this.labelInput.fill(label);
    await this.thresholdInput.fill(String(thresholdSeconds));
    await this.linesInput.fill(lines);
    await this.addWatchpointButton.click();
  }

  watchpointCard(label: string): Locator {
    return this.watchpointCards.filter({ has: this.page.getByRole('heading', { name: label }) });
  }

  departuresTableOf(label: string): Locator {
    return this.watchpointCard(label).getByRole('table');
  }

  async zoomOut(times: number) {
    await this.clickZoomControl(this.zoomOutButton, times);
  }

  async zoomIn(times: number) {
    await this.clickZoomControl(this.zoomInButton, times);
  }

  private async clickZoomControl(control: Locator, times: number) {
    for (let step = 0; step < times; step += 1) {
      await control.click();
      await this.page.waitForTimeout(500);
    }
  }
}
