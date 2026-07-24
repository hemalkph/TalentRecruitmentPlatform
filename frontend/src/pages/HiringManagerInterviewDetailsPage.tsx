import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewStatusBadge } from '../components/InterviewStatusBadge';
import { InterviewEvaluationPanel } from '../components/InterviewEvaluationPanel';
import { INTERVIEW_MODE_LABELS } from '../types/interview';
import type { HiringManagerInterviewDetails } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

export function HiringManagerInterviewDetailsPage() {
  const { interviewId } = useParams<{ interviewId: string }>();
  const [interview, setInterview] = useState<HiringManagerInterviewDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!interviewId) return;
    setLoading(true);
    setError('');
    try {
      setInterview(await interviewService.getAssignedInterview(interviewId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This interview was not found, or it is not assigned to you.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the interview.');
      }
    } finally {
      setLoading(false);
    }
  }, [interviewId]);

  useEffect(() => { void load(); }, [load]);

  const startPassed = interview ? new Date(interview.scheduledStartUtc).getTime() <= Date.now() : false;
  const canEvaluate = interview
    && !interview.evaluation
    && interview.status !== 'Cancelled'
    && startPassed;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Interview details</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/hiring-manager/interviews">
            Back to assigned interviews
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading interview…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : interview ? (
          <>
            <section className="candidate-card job-details">
              <div className="app-details__head">
                <div className="job-details__head">
                  <h2 className="job-details__title">Round {interview.roundNumber}: {interview.title}</h2>
                  <p className="job-card__org">
                    {interview.candidateName} · {interview.jobTitle} · {interview.organizationName}
                  </p>
                </div>
                <InterviewStatusBadge status={interview.status} />
              </div>

              <dl className="job-details__facts">
                <div><dt>Mode</dt><dd>{INTERVIEW_MODE_LABELS[interview.mode]}</dd></div>
                <div><dt>Starts</dt><dd>{formatDateTime(interview.scheduledStartUtc)}</dd></div>
                <div><dt>Ends</dt><dd>{formatDateTime(interview.scheduledEndUtc)}</dd></div>
                {interview.location && <div><dt>Location</dt><dd>{interview.location}</dd></div>}
                {interview.meetingLink && (
                  <div>
                    <dt>Meeting link</dt>
                    <dd>
                      <a href={interview.meetingLink} target="_blank" rel="noopener noreferrer">
                        Open link
                      </a>
                    </dd>
                  </div>
                )}
              </dl>

              {interview.notes && (
                <div className="job-details__section">
                  <h3 className="candidate-section-title">Notes from the recruiter</h3>
                  <p className="job-details__text">{interview.notes}</p>
                </div>
              )}
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Evaluation</h3>
              {interview.evaluation ? (
                <InterviewEvaluationPanel evaluation={interview.evaluation} />
              ) : interview.status === 'Cancelled' ? (
                <p className="candidate-empty">This interview was cancelled — no evaluation is required.</p>
              ) : canEvaluate ? (
                <>
                  <p className="candidate-empty">You have not submitted your evaluation yet.</p>
                  <Link className="auth-button" to={`/hiring-manager/interviews/${interview.id}/evaluate`}>
                    Submit evaluation
                  </Link>
                </>
              ) : (
                <p className="candidate-empty">
                  You can submit your evaluation once the interview’s scheduled start time has passed.
                </p>
              )}
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
