import { Link, Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

const ADMINISTRATOR_ROLE = 'Administrator';

/**
 * Guards routes that require the Administrator role. Unauthenticated users are sent
 * to login; authenticated non-Administrator users see an unauthorized state.
 * (Backend authorization is the real enforcement; this is UX only.)
 */
export function AdminRoute() {
  const { status, user } = useAuth();

  if (status === 'initializing') {
    return <div className="auth-status-screen">Loading…</div>;
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace />;
  }

  const isAdministrator = user?.roles.includes(ADMINISTRATOR_ROLE) ?? false;
  if (!isAdministrator) {
    return (
      <main className="auth-page">
        <section className="auth-card">
          <h1 className="auth-title">Not available</h1>
          <p className="auth-subtitle">
            Platform administration is only available to Administrator accounts.
          </p>
          <Link className="auth-button auth-button--ghost" to="/dashboard">
            Back to dashboard
          </Link>
        </section>
      </main>
    );
  }

  return <Outlet />;
}
