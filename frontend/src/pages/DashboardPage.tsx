import { Link } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

export function DashboardPage() {
  const { user, logout } = useAuth();
  const roles = user?.roles ?? [];
  const isCandidate = roles.includes('Candidate');
  const isRecruiter = roles.includes('Recruiter');

  return (
    <main className="dashboard-page">
      <section className="dashboard-card">
        <header className="dashboard-header">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Dashboard</h1>
          </div>
          <button type="button" className="auth-button auth-button--ghost" onClick={logout}>
            Log out
          </button>
        </header>

        {user ? (
          <dl className="dashboard-details">
            <div>
              <dt>Full name</dt>
              <dd>{user.fullName}</dd>
            </div>
            <div>
              <dt>Email</dt>
              <dd>{user.email}</dd>
            </div>
            <div>
              <dt>Roles</dt>
              <dd>{user.roles.length > 0 ? user.roles.join(', ') : '—'}</dd>
            </div>
            <div>
              <dt>Member since</dt>
              <dd>{new Date(user.createdAtUtc).toLocaleString()}</dd>
            </div>
          </dl>
        ) : (
          <p className="auth-status-screen">Loading your profile…</p>
        )}

        <nav className="dashboard-nav">
          {isCandidate && (
            <Link className="auth-button" to="/candidate/profile">
              Candidate profile
            </Link>
          )}
          {isCandidate && (
            <Link className="auth-button" to="/candidate/recommendations">
              Recommended jobs
            </Link>
          )}
          {isCandidate && (
            <Link className="auth-button" to="/candidate/applications">
              My applications
            </Link>
          )}
          {isRecruiter && (
            <Link className="auth-button" to="/recruiter/jobs">
              Manage jobs
            </Link>
          )}
          {/* Browse jobs is available to every authenticated role. */}
          <Link className="auth-button auth-button--ghost" to="/jobs">
            Browse jobs
          </Link>
        </nav>
      </section>
    </main>
  );
}
