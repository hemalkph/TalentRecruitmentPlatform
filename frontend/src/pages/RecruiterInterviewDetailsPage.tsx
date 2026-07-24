import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewStatusBadge } from '../components/InterviewStatusBadge';
import { InterviewEvaluationPanel } from '../components/InterviewEvaluationPanel';
import { INTERVIEW_MODE_LABELS } from '../types/interview';
import type { RecruiterInterviewDetails } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

export function RecruiterInterviewDetailsPage() {
  const { interviewId } = useParams<{ interviewId: string }>();
  const [interview, setInterview] = useState<RecruiterInterviewDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [actionError, setActionError] = useState('');
  const [cancelling, setCancelling] = useState(false);

  const load = useCallback(async () => {
    if (!interviewId) return;
    setLoading(true);
    setError('');
    try {
      setInterview(await interviewService.getRecruiterInterview(interviewId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This interview was not found, or you do not have access to it.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the interview.');
      }
    } finally {
      setLoading(false);
    }
  }, [interviewId]);

  useEffect(() => { void load(); }, [load]);

  const cancel = async () => {
    if (!interviewId) return;
    if (!window.confirm('Cancel this interview? The candidate’s existing status is kept, and this cannot be undone.')) {
      return;
    }
    setActionError('');
    setCancelling(true);
    try {
      setInterview(await interviewService.cancelInterview(interviewId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setActionError('This interview can no longer be cancelled (it is already completed or cancelled).');
        await load();
      } else {
        setActionError(err instanceof ApiError ? err.message : 'Failed to cancel the interview.');
      }
    } finally {
      setCancelling(false);
    }
  };

  const isScheduled = interview?.status === 'Scheduled';

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Interview details</h1>
          </div>
          {interview && (
            <Link
              className="auth-button auth-button--ghost"
              to={`/recruiter/applications/${interview.jobApplicationId}/interviews`}
            >
              Back to interviews
            </Link>
          )}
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
                <div><dt>Interviewer</dt><dd>{interview.hiringManagerName}</dd></div>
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
                {interview.completedAtUtc && (
                  <div><dt>Completed</dt><dd>{formatDateTime(interview.completedAtUtc)}</dd></div>
                )}
                {interview.cancelledAtUtc && (
                  <div><dt>Cancelled</dt><dd>{formatDateTime(interview.cancelledAtUtc)}</dd></div>
                )}
              </dl>

              {interview.notes && (
                <div className="job-details__section">
                  <h3 className="candidate-section-title">Notes for the interviewer</h3>
                  <p className="job-details__text">{interview.notes}</p>
                </div>
              )}

              {actionError && <p className="auth-alert" role="alert">{actionError}</p>}

              {isScheduled ? (
                <div className="interview-form__actions">
                  <Link className="auth-button" to={`/recruiter/interviews/${interview.id}/edit`}>
                    Edit / reschedule
                  </Link>
                  <button
                    type="button"
                    className="auth-button auth-button--danger"
                    onClick={cancel}
                    disabled={cancelling}
                  >
                    {cancelling ? 'Cancelling…' : 'Cancel interview'}
                  </button>
                </div>
              ) : (
                <p className="candidate-empty">
                  This interview is {interview.status.toLowerCase()} — it can no longer be edited or
                  cancelled.
                </p>
              )}
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Evaluation</h3>
              {interview.evaluation ? (
                <InterviewEvaluationPanel evaluation={interview.evaluation} />
              ) : (
                <p className="candidate-empty">
                  No evaluation has been submitted yet. The assigned hiring manager submits it after
                  the interview.
                </p>
              )}
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
