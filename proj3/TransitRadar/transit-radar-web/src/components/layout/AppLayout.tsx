import { useQueryClient } from '@tanstack/react-query';
import { NavLink, Outlet, useNavigate } from 'react-router';
import { useAuthStore } from '../../stores/authStore';
import { useRadarStore } from '../../stores/radarStore';

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-md px-3 py-1.5 text-sm font-medium transition-colors ${
    isActive ? 'bg-white/20 text-white' : 'text-white/80 hover:bg-white/10 hover:text-white'
  }`;

export function AppLayout() {
  const user = useAuthStore((state) => state.user);
  const logout = useAuthStore((state) => state.logout);
  const stopTracking = useRadarStore((state) => state.stopTracking);
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    stopTracking();
    queryClient.removeQueries({ queryKey: ['watchpoints'] });
    navigate('/login');
  };

  return (
    <div className="flex min-h-full flex-col">
      <header className="bg-ztm-500 shadow">
        <div className="mx-auto flex max-w-[1600px] flex-wrap items-center justify-between gap-3 px-4 py-2">
          <div className="flex items-center gap-6">
            <NavLink to="/radar" className="text-lg font-black tracking-tight text-white">
              TransitRadar<span className="ml-1 text-xs font-medium text-white/70">ZTM Gdańsk</span>
            </NavLink>
            <nav aria-label="Nawigacja główna" className="flex gap-1">
              <NavLink to="/radar" className={navLinkClass}>
                Radar
              </NavLink>
              <NavLink to="/my-watchpoints" className={navLinkClass}>
                Moje punkty
              </NavLink>
            </nav>
          </div>
          <div className="flex items-center gap-3 text-sm text-white">
            {user ? (
              <>
                <span data-testid="current-user">
                  Zalogowano: <strong>{user.login}</strong>
                </span>
                <button
                  type="button"
                  onClick={handleLogout}
                  className="rounded-md border border-white/40 px-3 py-1 font-medium hover:bg-white/10"
                >
                  Wyloguj
                </button>
              </>
            ) : (
              <NavLink to="/login" className={navLinkClass}>
                Zaloguj się
              </NavLink>
            )}
          </div>
        </div>
      </header>
      <main className="mx-auto w-full max-w-[1600px] flex-1 p-4">
        <Outlet />
      </main>
    </div>
  );
}
