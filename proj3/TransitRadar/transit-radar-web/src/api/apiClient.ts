import { useAuthStore } from '../stores/authStore';

export const API_BASE_URL: string = import.meta.env.VITE_API_URL || 'https://localhost:7081';

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

export async function apiFetch<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
  const token = useAuthStore.getState().token;
  const headers = new Headers(options.headers);

  if (!headers.has('Content-Type') && options.body) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  let response: Response;

  try {
    response = await fetch(`${API_BASE_URL}${endpoint}`, { ...options, headers });
  } catch {
    throw new ApiError('Brak połączenia z serwerem TransitRadar API.', 0);
  }

  if (response.status === 401) {
    const body = await response.json().catch(() => ({}));
    if (token) {
      useAuthStore.getState().logout();
    }
    throw new ApiError(body.error || 'Brak autoryzacji lub token JWT wygasł (401 Unauthorized).', 401);
  }

  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new ApiError(body.error || `Błąd serwera: ${response.status}`, response.status);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}
