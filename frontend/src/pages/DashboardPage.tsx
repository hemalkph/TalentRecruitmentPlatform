import { Link } from 'react-router-dom';
import { useAuth } from '../contexts/useAuth';

export function DashboardPage() {
  const { user, logout } = useAuth();
  const isCandidate = user?.roles.includes('Candidate') ?? false;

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

        {isCandidate && (
          <Link className="auth-button" to="/candidate/profile">
            Manage candidate profile
          </Link>
        )}
      </section>
    </main>
  );
}
