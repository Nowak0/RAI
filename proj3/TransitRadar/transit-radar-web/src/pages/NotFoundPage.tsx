import { Link } from 'react-router';

export function NotFoundPage() {
  return (
    <div className="mx-auto mt-16 max-w-md text-center">
      <h1 className="text-2xl font-bold text-slate-900">404 – Nie znaleziono strony</h1>
      <Link to="/radar" className="mt-4 inline-block text-sky-700 underline">
        Wróć do radaru
      </Link>
    </div>
  );
}
