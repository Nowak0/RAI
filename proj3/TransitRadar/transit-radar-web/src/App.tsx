import { Navigate, Route, Routes } from 'react-router';
import { AppLayout } from './components/layout/AppLayout';
import { RequireAuth } from './components/layout/RequireAuth';
import { LoginPage } from './pages/LoginPage';
import { MyWatchpointsPage } from './pages/MyWatchpointsPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { RadarPage } from './pages/RadarPage';

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/radar" replace />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="radar" element={<RadarPage />} />
        <Route
          path="my-watchpoints"
          element={
            <RequireAuth>
              <MyWatchpointsPage />
            </RequireAuth>
          }
        />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
