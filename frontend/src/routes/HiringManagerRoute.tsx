import { Link, Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

const HIRING_MANAGER_ROLE = 'HiringManager';

/**
 * Guards routes that require the HiringManager role. Unauthenticated users are sent
 * to login; authenticated non-HiringManager users see an unauthorized state.
 * (Backend authorization is the real enforcement; this is UX only.)
 */
export function HiringManagerRoute() {
  const { status, user } = useAuth();

  if (status === 'initializing') {
    return <div className="auth-status-screen">Loading…</div>;
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace />;
  }

  const isHiringManager = user?.roles.includes(HIRING_MANAGER_ROLE) ?? false;
  if (!isHiringManager) {
    return (
      <main className="auth-page">
        <section className="auth-card">
          <h1 className="auth-title">Not available</h1>
          <p className="auth-subtitle">
            The interview area is only available to Hiring Manager accounts.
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
