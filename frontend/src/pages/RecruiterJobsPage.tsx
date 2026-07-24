import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { jobService } from '../services/jobService';
import { ApiError } from '../services/apiClient';
import { EMPLOYMENT_TYPE_LABELS, WORKPLACE_TYPE_LABELS } from '../types/job';
import type { RecruiterJobResponse } from '../types/job';
import { formatDate } from '../utils/jobFormat';

export function RecruiterJobsPage() {
  const [jobs, setJobs] = useState<RecruiterJobResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [actionError, setActionError] = useState('');
  const [busyId, setBusyId] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoadError('');
    try {
      const list = await jobService.listMyJobs();
      setJobs(list);
    } catch (error) {
      setLoadError(error instanceof ApiError ? error.message : 'Failed to load your jobs.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const runAction = async (
    id: string,
    confirmMessage: string,
    action: () => Promise<unknown>,
  ) => {
    if (!window.confirm(confirmMessage)) return;
    setActionError('');
    setBusyId(id);
    try {
      await action();
      await load();
    } catch (error) {
      setActionError(error instanceof ApiError ? error.message : 'The action could not be completed.');
    } finally {
      setBusyId(null);
    }
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Manage jobs</h1>
          </div>
          <div className="job-topbar-actions">
            <Link className="auth-button" to="/recruiter/jobs/new">Create job</Link>
            <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
          </div>
        </header>

        {actionError && <p className="auth-alert" role="alert">{actionError}</p>}

        {loading ? (
          <p className="auth-status-screen">Loading your jobs…</p>
        ) : loadError ? (
          <p className="auth-alert" role="alert">{loadError}</p>
        ) : jobs.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              You have not created any jobs yet. Use “Create job” to add your first posting.
            </p>
          </section>
        ) : (
          <ul className="job-list">
            {jobs.map((job) => (
              <li key={job.id} className="job-card">
                <div className="job-card__head">
                  <h2 className="job-card__title">{job.title}</h2>
                  <span className={`job-badge job-badge--${job.status.toLowerCase()}`}>{job.status}</span>
                </div>
                <p className="job-card__org">
                  {job.organizationName} · {job.departmentName}
                </p>
                <dl className="job-card__meta">
                  <div><dt>Type</dt><dd>{EMPLOYMENT_TYPE_LABELS[job.employmentType]}</dd></div>
                  <div><dt>Workplace</dt><dd>{WORKPLACE_TYPE_LABELS[job.workplaceType]}</dd></div>
                  <div><dt>Created</dt><dd>{formatDate(job.createdAtUtc)}</dd></div>
                  <div><dt>Updated</dt><dd>{formatDate(job.updatedAtUtc)}</dd></div>
                </dl>
                <div className="job-card__actions">
                  <Link className="auth-button auth-button--ghost" to={`/recruiter/jobs/${job.id}/edit`}>
                    Edit
                  </Link>
                  {/* Only jobs past Draft can have received applications. */}
                  {job.status !== 'Draft' && (
                    <Link className="auth-button auth-button--ghost" to={`/recruiter/jobs/${job.id}/applications`}>
                      View applicants
                    </Link>
                  )}
                  {job.status !== 'Draft' && (
                    <Link className="auth-button auth-button--ghost" to={`/recruiter/jobs/${job.id}/ranked-applications`}>
                      Rank applicants
                    </Link>
                  )}
                  {job.status !== 'Draft' && (
                    <Link className="auth-button auth-button--ghost" to={`/recruiter/analytics/jobs/${job.id}`}>
                      View analytics
                    </Link>
                  )}
                  {job.status === 'Draft' && (
                    <button
                      type="button"
                      className="auth-button"
                      disabled={busyId === job.id}
                      onClick={() =>
                        runAction(job.id, `Publish "${job.title}"?`, () => jobService.publishJob(job.id))
                      }
                    >
                      Publish
                    </button>
                  )}
                  {job.status === 'Published' && (
                    <button
                      type="button"
                      className="auth-button"
                      disabled={busyId === job.id}
                      onClick={() =>
                        runAction(job.id, `Close "${job.title}"?`, () => jobService.closeJob(job.id))
                      }
                    >
                      Close
                    </button>
                  )}
                  {job.status !== 'Archived' && (
                    <button
                      type="button"
                      className="auth-button auth-button--ghost"
                      disabled={busyId === job.id}
                      onClick={() =>
                        runAction(
                          job.id,
                          `Archive "${job.title}"? It will no longer appear in browse results.`,
                          () => jobService.archiveJob(job.id),
                        )
                      }
                    >
                      Archive
                    </button>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
    </main>
  );
}
