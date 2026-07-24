import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { applicationService } from '../services/applicationService';
import { ApiError } from '../services/apiClient';
import { ApplicationStatusTimeline } from '../components/ApplicationStatusTimeline';
import { APPLICATION_STATUS_LABELS, canWithdraw } from '../types/application';
import type { CandidateApplicationDetails } from '../types/application';
import { EMPLOYMENT_TYPE_LABELS, WORKPLACE_TYPE_LABELS } from '../types/job';
import { formatDate, formatDateTime } from '../utils/jobFormat';

export function CandidateApplicationDetailsPage() {
  const { applicationId } = useParams<{ applicationId: string }>();
  const [app, setApp] = useState<CandidateApplicationDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [actionError, setActionError] = useState('');
  const [withdrawing, setWithdrawing] = useState(false);

  const load = useCallback(async () => {
    if (!applicationId) return;
    setError('');
    try {
      const details = await applicationService.getMyApplication(applicationId);
      setApp(details);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This application was not found.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the application.');
      }
    } finally {
      setLoading(false);
    }
  }, [applicationId]);

  useEffect(() => { void load(); }, [load]);

  const withdraw = async () => {
    if (!applicationId || !app) return;
    if (!window.confirm(`Withdraw your application for "${app.jobTitle}"? This cannot be undone.`)) return;
    setActionError('');
    setWithdrawing(true);
    try {
      const updated = await applicationService.withdrawApplication(applicationId);
      setApp(updated);
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setActionError('This application can no longer be withdrawn.');
        await load(); // refresh to reflect the true current status
      } else {
        setActionError(err instanceof ApiError ? err.message : 'Failed to withdraw the application.');
      }
    } finally {
      setWithdrawing(false);
    }
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Application details</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/candidate/applications">
            Back to my applications
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading application…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : app ? (
          <>
            <section className="candidate-card job-details">
              <div className="app-details__head">
                <div className="job-details__head">
                  <h2 className="job-details__title">{app.jobTitle}</h2>
                  <p className="job-card__org">{app.organizationName} · {app.departmentName}</p>
                </div>
                <span className={`app-badge app-badge--${app.status.toLowerCase()}`}>
                  {APPLICATION_STATUS_LABELS[app.status]}
                </span>
              </div>

              <dl className="job-details__facts">
                <div><dt>Location</dt><dd>{app.location || '—'}</dd></div>
                <div><dt>Employment type</dt><dd>{EMPLOYMENT_TYPE_LABELS[app.employmentType]}</dd></div>
                <div><dt>Workplace type</dt><dd>{WORKPLACE_TYPE_LABELS[app.workplaceType]}</dd></div>
                <div><dt>Applied</dt><dd>{formatDate(app.appliedAtUtc)}</dd></div>
                <div><dt>Last updated</dt><dd>{formatDate(app.updatedAtUtc)}</dd></div>
                {app.withdrawnAtUtc && (
                  <div><dt>Withdrawn</dt><dd>{formatDateTime(app.withdrawnAtUtc)}</dd></div>
                )}
              </dl>

              <div className="job-details__section">
                <h3 className="candidate-section-title">Cover letter</h3>
                {app.coverLetter
                  ? <p className="job-details__text">{app.coverLetter}</p>
                  : <p className="candidate-empty">No cover letter was submitted.</p>}
              </div>

              {canWithdraw(app.status) && (
                <div className="app-actions">
                  {actionError && <p className="auth-alert" role="alert">{actionError}</p>}
                  <button type="button" className="auth-button" onClick={withdraw} disabled={withdrawing}>
                    {withdrawing ? 'Withdrawing…' : 'Withdraw application'}
                  </button>
                </div>
              )}
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Status history</h3>
              <ApplicationStatusTimeline history={app.statusHistory} />
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
