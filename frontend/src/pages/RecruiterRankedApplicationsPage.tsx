import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { matchingService } from '../services/matchingService';
import { ApiError } from '../services/apiClient';
import { APPLICATION_STATUS_LABELS } from '../types/application';
import type { ApplicationStatus } from '../types/application';
import type { PagedResponse } from '../types/job';
import type { RankedApplicationListItem, RankedApplicationSearchFilters } from '../types/matching';
import { formatDate } from '../utils/jobFormat';

const PAGE_SIZE = 10;

const STATUS_OPTIONS: ApplicationStatus[] = [
  'Submitted', 'UnderReview', 'Shortlisted', 'InterviewScheduled', 'Selected', 'Rejected', 'Withdrawn',
];

export function RecruiterRankedApplicationsPage() {
  const { jobId } = useParams<{ jobId: string }>();
  const [statusInput, setStatusInput] = useState<ApplicationStatus | ''>('');
  const [minScoreInput, setMinScoreInput] = useState('');
  const [filters, setFilters] = useState<RankedApplicationSearchFilters>({ page: 1, pageSize: PAGE_SIZE });

  const [data, setData] = useState<PagedResponse<RankedApplicationListItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notFound, setNotFound] = useState(false);

  useEffect(() => {
    if (!jobId) return;
    let active = true;
    setLoading(true);
    setError('');
    setNotFound(false);
    matchingService.getRankedApplications(jobId, filters)
      .then((result) => { if (active) setData(result); })
      .catch((err) => {
        if (!active) return;
        if (err instanceof ApiError && err.status === 404) setNotFound(true);
        else setError(err instanceof ApiError ? err.message : 'Failed to load ranked applicants.');
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [jobId, filters]);

  const applyFilters = (event: FormEvent) => {
    event.preventDefault();
    setFilters({
      status: statusInput || undefined,
      minScore: minScoreInput.trim() === '' ? undefined : Number(minScoreInput),
      page: 1,
      pageSize: PAGE_SIZE,
    });
  };

  const goToPage = (page: number) => setFilters((current) => ({ ...current, page }));
  const currentPage = data?.page ?? 1;
  const totalPages = data?.totalPages ?? 0;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Ranked applicants</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/jobs">Back to my jobs</Link>
        </header>

        <p className="candidate-empty">
          Applicants ordered by a rule-based, weighted match score (highest first). Not an AI score.
        </p>

        {loading ? (
          <p className="auth-status-screen">Ranking applicants…</p>
        ) : notFound ? (
          <p className="auth-alert" role="alert">This job was not found, or you do not have access to it.</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : (
          <>
            <section className="candidate-card">
              <form className="job-filters" onSubmit={applyFilters}>
                <label className="auth-field">
                  <span>Status</span>
                  <select value={statusInput} onChange={(e) => setStatusInput(e.target.value as ApplicationStatus | '')}>
                    <option value="">All statuses</option>
                    {STATUS_OPTIONS.map((s) => <option key={s} value={s}>{APPLICATION_STATUS_LABELS[s]}</option>)}
                  </select>
                </label>
                <label className="auth-field">
                  <span>Minimum match score</span>
                  <input type="number" min={0} max={100} value={minScoreInput} placeholder="Any"
                    onChange={(e) => setMinScoreInput(e.target.value)} />
                </label>
                <div className="job-filters__actions">
                  <button type="submit" className="auth-button">Apply filters</button>
                </div>
              </form>
            </section>

            {!data || data.items.length === 0 ? (
              <section className="candidate-card">
                <p className="candidate-empty">No applicants match this filter yet.</p>
              </section>
            ) : (
              <>
                <ul className="job-list">
                  {data.items.map((app, index) => (
                    <li key={app.applicationId} className="app-card">
                      <div className="app-card__head">
                        <h2 className="app-card__title">
                          <span className="rank-number" aria-label={`Rank ${index + 1 + (currentPage - 1) * PAGE_SIZE}`}>
                            #{index + 1 + (currentPage - 1) * PAGE_SIZE}
                          </span>{' '}
                          <Link to={`/recruiter/applications/${app.applicationId}`}>{app.candidateName || 'Candidate'}</Link>
                        </h2>
                        <div className="match-scores match-scores--compact">
                          <span className="match-chip">Match score {app.score}%</span>
                          <span className="match-chip match-chip--muted">Coverage {app.requiredSkillCoveragePercentage}%</span>
                        </div>
                      </div>
                      {app.candidateHeadline && <p className="job-card__org">{app.candidateHeadline}</p>}
                      <dl className="job-card__meta">
                        <div><dt>Status</dt><dd>{APPLICATION_STATUS_LABELS[app.status]}</dd></div>
                        <div><dt>Applied</dt><dd>{formatDate(app.appliedAtUtc)}</dd></div>
                        <div><dt>Location</dt><dd>{app.candidateLocation || '—'}</dd></div>
                        <div><dt>Experience</dt><dd>{app.candidateYearsOfExperience}+ yrs</dd></div>
                        <div><dt>Skills</dt><dd>{app.matchedSkillSummary}</dd></div>
                      </dl>
                      {app.missingRequiredSkills.length > 0 && (
                        <p className="match-missing">Missing required: {app.missingRequiredSkills.join(', ')}</p>
                      )}
                      <div className="job-card__actions">
                        <Link className="auth-button auth-button--ghost" to={`/recruiter/applications/${app.applicationId}`}>
                          View applicant
                        </Link>
                      </div>
                    </li>
                  ))}
                </ul>

                <nav className="job-pagination" aria-label="Pagination">
                  <button type="button" className="auth-button auth-button--ghost" disabled={currentPage <= 1}
                    onClick={() => goToPage(currentPage - 1)}>Previous</button>
                  <span className="job-pagination__status">
                    Page {currentPage} of {Math.max(totalPages, 1)} · {data.totalCount} applicant(s)
                  </span>
                  <button type="button" className="auth-button auth-button--ghost" disabled={currentPage >= totalPages}
                    onClick={() => goToPage(currentPage + 1)}>Next</button>
                </nav>
              </>
            )}
          </>
        )}
      </div>
    </main>
  );
}
