import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { applicationService } from '../services/applicationService';
import { ApiError } from '../services/apiClient';
import { APPLICATION_STATUS_LABELS } from '../types/application';
import type { ApplicationStatus, RecruiterApplicationListItem } from '../types/application';
import type { PagedResponse } from '../types/job';
import { formatDate } from '../utils/jobFormat';

const PAGE_SIZE = 10;

const STATUS_OPTIONS: ApplicationStatus[] = [
  'Submitted', 'UnderReview', 'Shortlisted', 'InterviewScheduled', 'Selected', 'Rejected', 'Withdrawn',
];

export function RecruiterJobApplicationsPage() {
  const { jobId } = useParams<{ jobId: string }>();
  const [statusFilter, setStatusFilter] = useState<ApplicationStatus | ''>('');
  const [page, setPage] = useState(1);
  const [data, setData] = useState<PagedResponse<RecruiterApplicationListItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notFound, setNotFound] = useState(false);

  useEffect(() => {
    if (!jobId) return;
    let active = true;
    setLoading(true);
    setError('');
    setNotFound(false);
    applicationService
      .getJobApplications(jobId, { status: statusFilter || undefined, page, pageSize: PAGE_SIZE })
      .then((result) => { if (active) setData(result); })
      .catch((err) => {
        if (!active) return;
        if (err instanceof ApiError && err.status === 404) {
          setNotFound(true);
        } else {
          setError(err instanceof ApiError ? err.message : 'Failed to load applicants.');
        }
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [jobId, statusFilter, page]);

  const currentPage = data?.page ?? 1;
  const totalPages = data?.totalPages ?? 0;
  const jobTitle = data?.items[0]?.jobTitle;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Applicants{jobTitle ? ` · ${jobTitle}` : ''}</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/jobs">Back to my jobs</Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading applicants…</p>
        ) : notFound ? (
          <p className="auth-alert" role="alert">This job was not found, or you do not have access to it.</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : (
          <>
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

            {!data || data.items.length === 0 ? (
              <section className="candidate-card">
                <p className="candidate-empty">No applicants match this filter yet.</p>
              </section>
            ) : (
              <>
                <ul className="app-list">
                  {data.items.map((app) => (
                    <li key={app.id} className="app-card">
                      <div className="app-card__head">
                        <h2 className="app-card__title">
                          <Link to={`/recruiter/applications/${app.id}`}>{app.candidateName || 'Candidate'}</Link>
                        </h2>
                        <span className={`app-badge app-badge--${app.status.toLowerCase()}`}>
                          {APPLICATION_STATUS_LABELS[app.status]}
                        </span>
                      </div>
                      {app.candidateHeadline && <p className="job-card__org">{app.candidateHeadline}</p>}
                      <dl className="job-card__meta">
                        <div><dt>Applied</dt><dd>{formatDate(app.appliedAtUtc)}</dd></div>
                        <div><dt>Updated</dt><dd>{formatDate(app.updatedAtUtc)}</dd></div>
                      </dl>
                      <div className="job-card__actions">
                        <Link className="auth-button auth-button--ghost" to={`/recruiter/applications/${app.id}`}>
                          View applicant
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
                    Page {currentPage} of {Math.max(totalPages, 1)} · {data.totalCount} applicant(s)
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
          </>
        )}
      </div>
    </main>
  );
}
