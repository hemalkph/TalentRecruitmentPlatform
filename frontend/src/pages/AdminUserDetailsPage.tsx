import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { administrationService } from '../services/administrationService';
import { ApiError } from '../services/apiClient';
import { useAuth } from '../contexts/useAuth';
import { UserStatusBadge } from '../components/UserStatusBadge';
import { MANAGEABLE_ROLES, roleLabel } from '../types/administration';
import type { AdminUserDetails } from '../types/administration';
import { formatDate } from '../utils/jobFormat';

export function AdminUserDetailsPage() {
  const { userId } = useParams<{ userId: string }>();
  const { user: currentUser } = useAuth();
  const [user, setUser] = useState<AdminUserDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [statusBusy, setStatusBusy] = useState(false);
  const [statusError, setStatusError] = useState('');
  const [roleValue, setRoleValue] = useState('');
  const [roleBusy, setRoleBusy] = useState(false);
  const [roleError, setRoleError] = useState('');
  const [notice, setNotice] = useState('');

  const load = useCallback(async () => {
    if (!userId) return;
    setLoading(true);
    setError('');
    try {
      const details = await administrationService.getUser(userId);
      setUser(details);
      setRoleValue(details.roles[0] ?? '');
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This user was not found.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the user.');
      }
    } finally {
      setLoading(false);
    }
  }, [userId]);

  useEffect(() => { void load(); }, [load]);

  const isSelf = currentUser?.id === userId;

  const toggleStatus = async () => {
    if (!userId || !user) return;
    const deactivating = user.isActive;
    const message = deactivating
      ? 'Deactivate this account? The user will be blocked from logging in.'
      : 'Reactivate this account? The user will be able to log in again.';
    if (!window.confirm(message)) return;

    setStatusError('');
    setNotice('');
    setStatusBusy(true);
    try {
      const updated = await administrationService.setUserStatus(userId, { isActive: !user.isActive });
      setUser(updated);
      setNotice(
        deactivating
          ? 'Account deactivated. Note: any access token already issued to this user may remain valid until it expires; deactivation is enforced at the next login.'
          : 'Account reactivated.',
      );
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setStatusError(err.message || 'This action is not allowed.');
      } else if (err instanceof ApiError && err.status === 404) {
        setStatusError('This user was not found.');
      } else {
        setStatusError(err instanceof ApiError ? err.message : 'Failed to update the account status.');
      }
    } finally {
      setStatusBusy(false);
    }
  };

  const changeRole = async () => {
    if (!userId || !user || !roleValue) return;
    if (roleValue === user.roles[0] && user.roles.length === 1) return;
    if (!window.confirm(`Change this user's role to ${roleLabel(roleValue)}? This replaces their current role.`)) {
      return;
    }
    setRoleError('');
    setNotice('');
    setRoleBusy(true);
    try {
      const updated = await administrationService.setUserRole(userId, { role: roleValue });
      setUser(updated);
      setRoleValue(updated.roles[0] ?? '');
      setNotice(`Role updated to ${roleLabel(updated.roles[0] ?? roleValue)}.`);
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setRoleError(err.message || 'This role change is not allowed.');
      } else if (err instanceof ApiError && err.status === 400) {
        setRoleError(err.message || 'That is not a valid role.');
      } else if (err instanceof ApiError && err.status === 404) {
        setRoleError('This user was not found.');
      } else {
        setRoleError(err instanceof ApiError ? err.message : 'Failed to change the role.');
      }
    } finally {
      setRoleBusy(false);
    }
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">User details</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/admin/users">Back to users</Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading user…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : user ? (
          <>
            {notice && <p className="auth-success" role="status">{notice}</p>}

            <section className="candidate-card job-details">
              <div className="app-details__head">
                <div className="job-details__head">
                  <h2 className="job-details__title">{user.fullName}</h2>
                  <p className="job-card__org">{user.email}</p>
                </div>
                <UserStatusBadge isActive={user.isActive} />
              </div>

              <dl className="job-details__facts">
                <div><dt>Role</dt><dd>{user.roles.map(roleLabel).join(', ') || '—'}</dd></div>
                <div><dt>Joined</dt><dd>{formatDate(user.createdAtUtc)}</dd></div>
                <div><dt>Candidate profile</dt><dd>{user.hasCandidateProfile ? 'Yes' : 'No'}</dd></div>
                <div><dt>Jobs created</dt><dd>{user.jobsCreatedCount}</dd></div>
                <div><dt>Interviews assigned</dt><dd>{user.assignedInterviewsCount}</dd></div>
              </dl>
              {isSelf && (
                <p className="candidate-empty">This is your own account. You cannot deactivate or demote yourself.</p>
              )}
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Account status</h3>
              {statusError && <p className="auth-alert" role="alert">{statusError}</p>}
              <p className="candidate-empty">
                {user.isActive
                  ? 'This account is active. Deactivating it blocks future logins.'
                  : 'This account is deactivated and cannot log in.'}
              </p>
              <button
                type="button"
                className={`auth-button ${user.isActive ? 'auth-button--danger' : ''}`}
                onClick={toggleStatus}
                disabled={statusBusy}
              >
                {statusBusy ? 'Working…' : user.isActive ? 'Deactivate account' : 'Reactivate account'}
              </button>
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Role</h3>
              {roleError && <p className="auth-alert" role="alert">{roleError}</p>}
              <label className="auth-field" htmlFor="role-select">
                <span>Business role</span>
                <select
                  id="role-select"
                  value={roleValue}
                  onChange={(e) => setRoleValue(e.target.value)}
                  disabled={roleBusy}
                >
                  {MANAGEABLE_ROLES.map((r) => (
                    <option key={r} value={r}>{roleLabel(r)}</option>
                  ))}
                </select>
              </label>
              <button
                type="button"
                className="auth-button"
                onClick={changeRole}
                disabled={roleBusy || roleValue === '' || (user.roles.length === 1 && roleValue === user.roles[0])}
              >
                {roleBusy ? 'Working…' : 'Change role'}
              </button>
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
