import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewStatusBadge } from '../components/InterviewStatusBadge';
import { INTERVIEW_MODE_LABELS } from '../types/interview';
import type { CandidateInterviewDetails } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

export function CandidateInterviewDetailsPage() {
  const { interviewId } = useParams<{ interviewId: string }>();
  const [interview, setInterview] = useState<CandidateInterviewDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!interviewId) return;
    setLoading(true);
    setError('');
    try {
      setInterview(await interviewService.getMyInterview(interviewId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This interview was not found, or it is not one of yours.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the interview.');
      }
    } finally {
      setLoading(false);
    }
  }, [interviewId]);

  useEffect(() => { void load(); }, [load]);

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Interview details</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/candidate/interviews">
            Back to my interviews
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading interview…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : interview ? (
          <section className="candidate-card job-details">
            <div className="app-details__head">
              <div className="job-details__head">
                <h2 className="job-details__title">{interview.title}</h2>
                <p className="job-card__org">{interview.jobTitle} · {interview.organizationName}</p>
              </div>
              <InterviewStatusBadge status={interview.status} />
            </div>

            <dl className="job-details__facts">
              <div><dt>Round</dt><dd>{interview.roundNumber}</dd></div>
              <div><dt>Mode</dt><dd>{INTERVIEW_MODE_LABELS[interview.mode]}</dd></div>
              <div><dt>Starts</dt><dd>{formatDateTime(interview.scheduledStartUtc)}</dd></div>
              <div><dt>Ends</dt><dd>{formatDateTime(interview.scheduledEndUtc)}</dd></div>
              {interview.location && (
                <div><dt>Location</dt><dd>{interview.location}</dd></div>
              )}
            </dl>

            {interview.mode === 'Online' && interview.meetingLink && (
              <div className="job-details__section">
                <h3 className="candidate-section-title">Joining the interview</h3>
                <a
                  className="auth-button"
                  href={interview.meetingLink}
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  Open meeting link for “{interview.title}”
                </a>
              </div>
            )}

            <p className="candidate-empty">
              Bring any materials your recruiter requested. Evaluation feedback is not shown to
              candidates.
            </p>
          </section>
        ) : null}
      </div>
    </main>
  );
}
