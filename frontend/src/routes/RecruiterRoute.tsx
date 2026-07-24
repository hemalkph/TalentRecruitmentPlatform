import { Link, Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

const RECRUITER_ROLE = 'Recruiter';

/**
 * Guards routes that require the Recruiter role. Unauthenticated users are sent
 * to login; authenticated non-Recruiter users see an unauthorized state.
 * (Backend authorization is the real enforcement; this is UX only.)
 */
export function RecruiterRoute() {
  const { status, user } = useAuth();

  if (status === 'initializing') {
    return <div className="auth-status-screen">Loading…</div>;
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace />;
  }

  const isRecruiter = user?.roles.includes(RECRUITER_ROLE) ?? false;
  if (!isRecruiter) {
    return (
      <main className="auth-page">
        <section className="auth-card">
          <h1 className="auth-title">Not available</h1>
          <p className="auth-subtitle">
            Job management is only available to Recruiter accounts.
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
