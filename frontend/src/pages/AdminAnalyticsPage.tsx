import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { analyticsService } from '../services/analyticsService';
import { ApiError } from '../services/apiClient';
import { AnalyticsMetricCard, StatusCountList } from '../components/AnalyticsMetricCard';
import { HiringFunnelDisplay } from '../components/HiringFunnelDisplay';
import { roleLabel } from '../types/administration';
import type { AdminAnalyticsOverview, HiringFunnel } from '../types/analytics';

/** date input (yyyy-MM-dd) → UTC ISO at the start/end of that day, or undefined. */
function rangeIso(from: string, to: string): { fromUtc?: string; toUtc?: string } {
  return {
    fromUtc: from ? `${from}T00:00:00.000Z` : undefined,
    toUtc: to ? `${to}T23:59:59.999Z` : undefined,
  };
}

export function AdminAnalyticsPage() {
  const [overview, setOverview] = useState<AdminAnalyticsOverview | null>(null);
  const [funnel, setFunnel] = useState<HiringFunnel | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [fromInput, setFromInput] = useState('');
  const [toInput, setToInput] = useState('');
  const [range, setRange] = useState<{ fromUtc?: string; toUtc?: string }>({});

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [ov, fn] = await Promise.all([
        analyticsService.getAdminOverview(range),
        analyticsService.getHiringFunnel(range),
      ]);
      setOverview(ov);
      setFunnel(fn);
    } catch (err) {
      if (err instanceof ApiError && err.status === 400) {
        setError('Please check the date range — the "to" date cannot be before the "from" date.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load analytics.');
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

  const usersByRole = (overview?.usersByRole ?? []).map((r) => ({ status: roleLabel(r.status), count: r.count }));

  return (
    <main className="candidate-page">
      <div className="candidate-container candidate-container--wide">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Platform analytics</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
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
          <p className="candidate-empty">
            Date filters apply to time-bounded aggregates (jobs, applications, interviews, evaluations,
            recent audit activity). Totals such as user and organization counts are always current.
          </p>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading analytics…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : overview && funnel ? (
          <>
            <section className="candidate-card">
              <h3 className="candidate-section-title">People</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total users" value={overview.totalUsers} />
                <AnalyticsMetricCard label="Active users" value={overview.activeUsers} />
                <AnalyticsMetricCard label="Deactivated users" value={overview.inactiveUsers} />
                <AnalyticsMetricCard label="Organizations" value={overview.organizations} />
                <AnalyticsMetricCard label="Departments" value={overview.departments} />
              </div>
              <StatusCountList title="Users by role" counts={usersByRole} />
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Jobs & applications</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total jobs" value={overview.totalJobs} />
                <AnalyticsMetricCard label="Total applications" value={overview.totalApplications} />
                <AnalyticsMetricCard label="Selected applications" value={overview.selectedApplications} />
                <AnalyticsMetricCard label="Rejected applications" value={overview.rejectedApplications} />
              </div>
              <StatusCountList title="Jobs by current status" counts={overview.jobsByStatus} />
              <StatusCountList title="Applications by current status" counts={overview.applicationsByStatus} />
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Interviews & evaluations</h3>
              <div className="metric-grid">
                <AnalyticsMetricCard label="Total interviews" value={overview.totalInterviews} />
                <AnalyticsMetricCard label="Evaluations submitted" value={overview.evaluationsSubmitted} />
                <AnalyticsMetricCard label="Recent audit activity" value={overview.recentAuditActivityCount} />
              </div>
              <StatusCountList title="Interviews by current status" counts={overview.interviewsByStatus} />
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Hiring funnel (current status)</h3>
              <HiringFunnelDisplay funnel={funnel} />
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
