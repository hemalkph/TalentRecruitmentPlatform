import { Link, Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

const CANDIDATE_ROLE = 'Candidate';

/**
 * Guards routes that require the Candidate role. Unauthenticated users are sent
 * to login; authenticated non-Candidate users see an unauthorized state.
 * (Backend authorization is the real enforcement; this is UX only.)
 */
export function CandidateRoute() {
  const { status, user } = useAuth();

  if (status === 'initializing') {
    return <div className="auth-status-screen">Loading…</div>;
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace />;
  }

  const isCandidate = user?.roles.includes(CANDIDATE_ROLE) ?? false;
  if (!isCandidate) {
    return (
      <main className="auth-page">
        <section className="auth-card">
          <h1 className="auth-title">Not available</h1>
          <p className="auth-subtitle">
            The candidate profile area is only available to Candidate accounts.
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
