import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';
import type { AuthUser } from '../types/transit';

export const AUTH_STORAGE_KEY = 'transit-radar-auth';

interface AuthState {
  token: string | null;
  user: AuthUser | null;
  expiresAt: string | null;
  setAuth: (token: string, user: AuthUser, expiresAt?: string | null) => void;
  logout: () => void;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      expiresAt: null,
      setAuth: (token, user, expiresAt = null) => set({ token, user, expiresAt }),
      logout: () => set({ token: null, user: null, expiresAt: null }),
    }),
    {
      name: AUTH_STORAGE_KEY,
      storage: createJSONStorage(() => localStorage),
    },
  ),
);

export const selectIsAuthenticated = (state: AuthState) => Boolean(state.token);
