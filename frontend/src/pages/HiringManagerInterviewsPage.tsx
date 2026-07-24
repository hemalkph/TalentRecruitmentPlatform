import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewStatusBadge } from '../components/InterviewStatusBadge';
import { INTERVIEW_MODE_LABELS } from '../types/interview';
import type { HiringManagerInterviewListItem } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

export function HiringManagerInterviewsPage() {
  const [interviews, setInterviews] = useState<HiringManagerInterviewListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const page = await interviewService.getAssignedInterviews({ page: 1, pageSize: 50 });
      setInterviews(page.items);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load your assigned interviews.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Assigned interviews</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading your interviews…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : interviews.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              You have no assigned interviews yet. When a recruiter assigns you as the interviewer,
              it will appear here.
            </p>
          </section>
        ) : (
          <ul className="interview-list">
            {interviews.map((iv) => (
              <li key={iv.id} className="interview-card">
                <div className="interview-card__head">
                  <div>
                    <h2 className="interview-card__title">Round {iv.roundNumber}: {iv.title}</h2>
                    <p className="job-card__org">
                      {iv.candidateName} · {iv.jobTitle} · {iv.organizationName}
                    </p>
                  </div>
                  <InterviewStatusBadge status={iv.status} />
                </div>
                <dl className="interview-card__facts">
                  <div><dt>Mode</dt><dd>{INTERVIEW_MODE_LABELS[iv.mode]}</dd></div>
                  <div><dt>Starts</dt><dd>{formatDateTime(iv.scheduledStartUtc)}</dd></div>
                  <div><dt>Ends</dt><dd>{formatDateTime(iv.scheduledEndUtc)}</dd></div>
                  <div><dt>Evaluation</dt><dd>{iv.hasEvaluation ? 'Submitted' : 'Not yet submitted'}</dd></div>
                </dl>
                <Link className="auth-button auth-button--ghost" to={`/hiring-manager/interviews/${iv.id}`}>
                  View details
                </Link>
              </li>
            ))}
          </ul>
        )}
      </div>
    </main>
  );
}
