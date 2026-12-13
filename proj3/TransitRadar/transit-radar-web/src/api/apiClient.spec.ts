import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useAuthStore } from '../stores/authStore';
import { ApiError, apiFetch } from './apiClient';

const jsonResponse = (status: number, body: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });

describe('apiFetch', () => {
  const fetchMock = vi.fn<typeof fetch>();

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock);
    useAuthStore.getState().setAuth('jwt-token-123', { id: 'u1', login: 'student' });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    fetchMock.mockReset();
    useAuthStore.getState().logout();
  });

  it('dołącza nagłówek Authorization: Bearer z magazynu Zustand', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(200, []));

    await apiFetch('/api/watchpoints');

    const headers = fetchMock.mock.calls[0][1]?.headers as Headers;
    expect(headers.get('Authorization')).toBe('Bearer jwt-token-123');
  });

  it('wylogowuje użytkownika po odpowiedzi 401 Unauthorized', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(401, { error: 'Token wygasł' }));

    await expect(apiFetch('/api/watchpoints')).rejects.toMatchObject({ status: 401 });
    expect(useAuthStore.getState().token).toBeNull();
  });

  it('przekazuje komunikat błędu z API i obsługuje 204 No Content', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(409, { error: 'Przystanek jest już obserwowany' }));
    await expect(apiFetch('/api/watchpoints', { method: 'POST', body: '{}' })).rejects.toEqual(
      new ApiError('Przystanek jest już obserwowany', 409),
    );

    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 }));
    await expect(apiFetch('/api/watchpoints/1', { method: 'DELETE' })).resolves.toBeUndefined();
  });

  it('synchronizuje token z localStorage', () => {
    expect(localStorage.getItem('transit-radar-auth')).toContain('jwt-token-123');
  });
});
