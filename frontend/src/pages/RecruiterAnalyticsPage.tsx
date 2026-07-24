import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { analyticsService } from '../services/analyticsService';
import { ApiError } from '../services/apiClient';
import { AnalyticsMetricCard, StatusCountList } from '../components/AnalyticsMetricCard';
import type { RecruiterAnalyticsOverview } from '../types/analytics';

function rangeIso(from: string, to: string): { fromUtc?: string; toUtc?: string } {
  return {
    fromUtc: from ? `${from}T00:00:00.000Z` : undefined,
    toUtc: to ? `${to}T23:59:59.999Z` : undefined,
  };
}

export function RecruiterAnalyticsPage() {
  const [overview, setOverview] = useState<RecruiterAnalyticsOverview | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [fromInput, setFromInput] = useState('');
  const [toInput, setToInput] = useState('');
  const [range, setRange] = useState<{ fromUtc?: string; toUtc?: string }>({});

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      setOverview(await analyticsService.getRecruiterOverview(range));
    } catch (err) {
      if (err instanceof ApiError && err.status === 400) {
        setError('Please check the date range — the "to" date cannot be before the "from" date.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load your analytics.');
      }
    } finally {
      setLoading(false);
    }
  }, [range]);

  useEffect(() => { void load(); }, [load]);

  const applyRange = (event: React.FormEvent) => {
    event.preventDefault();
    setRange(rangeIso(fromInput, toInput));
  };

  const clearRange = () => {
    setFromInput('');
    setToInput('');
    setRange({});
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container candidate-container--wide">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">My hiring analytics</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/jobs">Back to jobs</Link>
        </header>

        <section className="candidate-card">
          <form className="admin-filters" onSubmit={applyRange}>
            <label className="auth-field" htmlFor="from-date">
              <span>From (UTC)</span>
              <input id="from-date" type="date" value={fromInput} onChange={(e) => setFromInput(e.target.value)} />
            </label>
            <label className="auth-field" htmlFor="to-date">
              <span>To (UTC)</span>
              <input id="to-date" type="date" value={toInput} onChange={(e) => setToInput(e.target.value)} />
            </label>
            <button type="submit" className="auth-button">Apply range</button>
            <button type="button" className="auth-button auth-button--ghost" onClick={clearRange}>Clear</button>
          </form>
          <p className="candidate-empty">These figures cover only jobs you created.</p>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading your analytics…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : overview ? (
          <>
            <section className="candidate-card">
              <h3 className="candidate-section-title">Jobs</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total jobs" value={overview.totalJobs} />
                <AnalyticsMetricCard label="Published" value={overview.publishedJobs} />
                <AnalyticsMetricCard label="Draft" value={overview.draftJobs} />
                <AnalyticsMetricCard label="Closed" value={overview.closedJobs} />
              </div>
              <StatusCountList title="Jobs by current status" counts={overview.jobsByStatus} />
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Applications & outcomes</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total applications" value={overview.totalApplications} />
                <AnalyticsMetricCard label="Selected candidates" value={overview.selectedCandidates} />
              </div>
              <StatusCountList title="Applications by current status" counts={overview.applicationsByStatus} />
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Interviews & evaluations</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Scheduled" value={overview.scheduledInterviews} />
                <AnalyticsMetricCard label="Completed" value={overview.completedInterviews} />
                <AnalyticsMetricCard label="Cancelled" value={overview.cancelledInterviews} />
                <AnalyticsMetricCard label="Evaluations submitted" value={overview.evaluationsSubmitted} />
              </div>
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Top jobs by applications</h3>
              {overview.topJobsByApplications.length === 0 ? (
                <p className="candidate-empty">No applications yet.</p>
              ) : (
                <ul className="top-jobs">
                  {overview.topJobsByApplications.map((job) => (
                    <li key={job.jobPostingId} className="top-jobs__row">
                      <span className="top-jobs__title">{job.jobTitle}</span>
                      <span className="top-jobs__count">{job.applicationCount} application{job.applicationCount === 1 ? '' : 's'}</span>
                      <Link className="auth-button auth-button--ghost" to={`/recruiter/analytics/jobs/${job.jobPostingId}`}>
                        View job analytics
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
