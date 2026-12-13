import { useState, type FormEvent } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { transitApi } from '../api/transitApi';
import { selectIsAuthenticated, useAuthStore } from '../stores/authStore';

export function LoginPage() {
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [info, setInfo] = useState<string | null>(null);
  const setAuth = useAuthStore((state) => state.setAuth);
  const isAuthenticated = useAuthStore(selectIsAuthenticated);
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const location = useLocation();
  const redirectTo = (location.state as { from?: string } | null)?.from ?? '/my-watchpoints';

  const loginMutation = useMutation({
    mutationFn: () => transitApi.login({ login, password }),
    onSuccess: (data) => {
      setAuth(data.token, data.user, data.expiresAt);
      queryClient.invalidateQueries({ queryKey: ['watchpoints'] });
      navigate(redirectTo, { replace: true });
    },
  });

  const registerMutation = useMutation({
    mutationFn: () => transitApi.register({ login, password }),
    onSuccess: (user) => {
      setInfo(`Konto „${user.login}” zostało utworzone – możesz się zalogować.`);
      loginMutation.reset();
    },
  });

  if (isAuthenticated && !loginMutation.isSuccess) {
    return <Navigate to={redirectTo} replace />;
  }

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    setInfo(null);
    registerMutation.reset();
    loginMutation.mutate();
  };

  const error = loginMutation.error ?? registerMutation.error;

  return (
    <div className="mx-auto mt-10 max-w-sm rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <h1 className="text-xl font-bold text-slate-900">Logowanie do TransitRadar</h1>
      <p className="mt-1 text-sm text-slate-500">Zaloguj się, aby zarządzać własnymi punktami przesiadkowymi.</p>
      <form onSubmit={handleSubmit} className="mt-5 space-y-3">
        <input
          value={login}
          onChange={(event) => setLogin(event.target.value)}
          placeholder="Login"
          aria-label="Login"
          autoComplete="username"
          required
          minLength={3}
          maxLength={50}
          className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-sky-500 focus:outline-none"
        />
        <input
          type="password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          placeholder="Hasło"
          aria-label="Hasło"
          autoComplete="current-password"
          required
          className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-sky-500 focus:outline-none"
        />
        <div className="flex gap-2">
          <button
            type="submit"
            disabled={loginMutation.isPending}
            className="flex-1 rounded-md bg-ztm-500 px-3 py-2 text-sm font-semibold text-white hover:bg-ztm-600 disabled:opacity-50"
          >
            {loginMutation.isPending ? 'Logowanie…' : 'Zaloguj'}
          </button>
          <button
            type="button"
            onClick={() => {
              setInfo(null);
              loginMutation.reset();
              registerMutation.mutate();
            }}
            disabled={registerMutation.isPending || !login || !password}
            className="flex-1 rounded-md border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
          >
            {registerMutation.isPending ? 'Rejestrowanie…' : 'Zarejestruj'}
          </button>
        </div>
      </form>
      {info && (
        <p role="status" className="mt-3 rounded-md bg-emerald-50 px-3 py-2 text-sm text-emerald-800">
          {info}
        </p>
      )}
      {error && (
        <p role="alert" className="mt-3 rounded-md bg-red-50 px-3 py-2 text-sm text-red-800">
          {error.message}
        </p>
      )}
      <p className="mt-4 text-xs text-slate-400">Hasło: min. 6 znaków. Login: 3–50 znaków, bez spacji.</p>
    </div>
  );
}
