import { useBridgeStore } from '../stores/bridgeStore';

export class RemoteApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'RemoteApiError';
    this.status = status;
  }
}

export async function apiFetch<T>(endpoint: string, signal?: AbortSignal): Promise<T> {
  const bridge = useBridgeStore();
  const headers = new Headers();

  if (bridge.jwtToken) {
    headers.set('Authorization', `Bearer ${bridge.jwtToken}`);
  }

  let response: Response;
  try {
    response = await fetch(`${bridge.apiBaseUrl}${endpoint}`, { headers, signal });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }
    throw new RemoteApiError('Brak połączenia z TransitRadar API.', 0);
  }

  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new RemoteApiError(body.error || `Błąd serwera: ${response.status}`, response.status);
  }

  return response.json() as Promise<T>;
}
