import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { analyticsService } from '../services/analyticsService';
import { ApiError } from '../services/apiClient';
import { AnalyticsMetricCard, StatusCountList } from '../components/AnalyticsMetricCard';
import type { RecruiterJobAnalytics } from '../types/analytics';

export function RecruiterJobAnalyticsPage() {
  const { jobId } = useParams<{ jobId: string }>();
  const [analytics, setAnalytics] = useState<RecruiterJobAnalytics | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!jobId) return;
    setLoading(true);
    setError('');
    try {
      setAnalytics(await analyticsService.getRecruiterJobAnalytics(jobId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This job was not found, or it is not one of yours.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load job analytics.');
      }
    } finally {
      setLoading(false);
    }
  }, [jobId]);

  useEffect(() => { void load(); }, [load]);

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Job analytics</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/analytics">Back to analytics</Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading job analytics…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : analytics ? (
          <>
            <section className="candidate-card">
              <h2 className="job-details__title">{analytics.jobTitle}</h2>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total applications" value={analytics.totalApplications} />
                <AnalyticsMetricCard label="Selected candidates" value={analytics.selectedCandidates} />
                <AnalyticsMetricCard label="Evaluations submitted" value={analytics.evaluationsSubmitted} />
              </div>
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Interviews</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Scheduled" value={analytics.scheduledInterviews} />
                <AnalyticsMetricCard label="Completed" value={analytics.completedInterviews} />
                <AnalyticsMetricCard label="Cancelled" value={analytics.cancelledInterviews} />
              </div>
            </section>

            <section className="candidate-card">
              <StatusCountList title="Applications by current status" counts={analytics.applicationsByStatus} />
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
