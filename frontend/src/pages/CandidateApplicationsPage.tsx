import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { applicationService } from '../services/applicationService';
import { ApiError } from '../services/apiClient';
import { APPLICATION_STATUS_LABELS } from '../types/application';
import type {
  ApplicationStatus,
  CandidateApplicationListItem,
} from '../types/application';
import type { PagedResponse } from '../types/job';
import { formatDate } from '../utils/jobFormat';

const PAGE_SIZE = 10;

const STATUS_OPTIONS: ApplicationStatus[] = [
  'Submitted', 'UnderReview', 'Shortlisted', 'InterviewScheduled', 'Selected', 'Rejected', 'Withdrawn',
];

export function CandidateApplicationsPage() {
  const [statusFilter, setStatusFilter] = useState<ApplicationStatus | ''>('');
  const [page, setPage] = useState(1);
  const [data, setData] = useState<PagedResponse<CandidateApplicationListItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    applicationService
      .getMyApplications({ status: statusFilter || undefined, page, pageSize: PAGE_SIZE })
      .then((result) => { if (active) setData(result); })
      .catch((err) => {
        if (active) setError(err instanceof ApiError ? err.message : 'Failed to load your applications.');
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [statusFilter, page]);

  const currentPage = data?.page ?? 1;
  const totalPages = data?.totalPages ?? 0;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">My applications</h1>
          </div>
          <div className="job-topbar-actions">
            <Link className="auth-button auth-button--ghost" to="/jobs">Browse jobs</Link>
            <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
          </div>
        </header>

        <section className="candidate-card">
          <label className="auth-field app-filter">
            <span>Filter by status</span>
            <select
              value={statusFilter}
              onChange={(e) => { setStatusFilter(e.target.value as ApplicationStatus | ''); setPage(1); }}
            >
              <option value="">All statuses</option>
              {STATUS_OPTIONS.map((s) => (
                <option key={s} value={s}>{APPLICATION_STATUS_LABELS[s]}</option>
              ))}
            </select>
          </label>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading your applications…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : !data || data.items.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              You have not applied to any jobs yet. Browse jobs to get started.
            </p>
          </section>
        ) : (
          <>
            <ul className="app-list">
              {data.items.map((app) => (
                <li key={app.id} className="app-card">
                  <div className="app-card__head">
                    <h2 className="app-card__title">
                      <Link to={`/candidate/applications/${app.id}`}>{app.jobTitle}</Link>
                    </h2>
                    <span className={`app-badge app-badge--${app.status.toLowerCase()}`}>
                      {APPLICATION_STATUS_LABELS[app.status]}
                    </span>
                  </div>
                  <p className="job-card__org">{app.organizationName} · {app.departmentName}</p>
                  <dl className="job-card__meta">
                    <div><dt>Applied</dt><dd>{formatDate(app.appliedAtUtc)}</dd></div>
                    <div><dt>Updated</dt><dd>{formatDate(app.updatedAtUtc)}</dd></div>
                  </dl>
                  <div className="job-card__actions">
                    <Link className="auth-button auth-button--ghost" to={`/candidate/applications/${app.id}`}>
                      View details
                    </Link>
                  </div>
                </li>
              ))}
            </ul>

            <nav className="job-pagination" aria-label="Pagination">
              <button
                type="button"
                className="auth-button auth-button--ghost"
                disabled={currentPage <= 1}
                onClick={() => setPage((p) => p - 1)}
              >
                Previous
              </button>
              <span className="job-pagination__status">
                Page {currentPage} of {Math.max(totalPages, 1)} · {data.totalCount} application(s)
              </span>
              <button
                type="button"
                className="auth-button auth-button--ghost"
                disabled={currentPage >= totalPages}
                onClick={() => setPage((p) => p + 1)}
              >
                Next
              </button>
            </nav>
          </>
        )}
      </div>
    </main>
  );
}
