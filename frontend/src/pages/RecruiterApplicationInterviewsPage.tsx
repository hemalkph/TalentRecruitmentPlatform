import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewStatusBadge } from '../components/InterviewStatusBadge';
import { INTERVIEW_MODE_LABELS } from '../types/interview';
import type { RecruiterInterviewListItem } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

export function RecruiterApplicationInterviewsPage() {
  const { applicationId } = useParams<{ applicationId: string }>();
  const [interviews, setInterviews] = useState<RecruiterInterviewListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!applicationId) return;
    setLoading(true);
    setError('');
    try {
      setInterviews(await interviewService.getApplicationInterviews(applicationId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This application was not found, or you do not have access to it.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load interviews.');
      }
    } finally {
      setLoading(false);
    }
  }, [applicationId]);

  useEffect(() => { void load(); }, [load]);

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Interviews</h1>
          </div>
          {applicationId && (
            <Link className="auth-button auth-button--ghost" to={`/recruiter/applications/${applicationId}`}>
              Back to applicant
            </Link>
          )}
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading interviews…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : (
          <>
            <div className="candidate-toolbar">
              <Link className="auth-button" to={`/recruiter/applications/${applicationId}/interviews/new`}>
                Schedule a new round
              </Link>
            </div>

            {interviews.length === 0 ? (
              <section className="candidate-card">
                <p className="candidate-empty">
                  No interviews have been scheduled for this application yet. Only Shortlisted
                  applications can be scheduled.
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
                          {iv.candidateName} · interviewer {iv.hiringManagerName}
                        </p>
                      </div>
                      <InterviewStatusBadge status={iv.status} />
                    </div>
                    <dl className="interview-card__facts">
                      <div><dt>Mode</dt><dd>{INTERVIEW_MODE_LABELS[iv.mode]}</dd></div>
                      <div><dt>Starts</dt><dd>{formatDateTime(iv.scheduledStartUtc)}</dd></div>
                      <div><dt>Ends</dt><dd>{formatDateTime(iv.scheduledEndUtc)}</dd></div>
                      <div><dt>Evaluation</dt><dd>{iv.hasEvaluation ? 'Submitted' : 'Pending'}</dd></div>
                    </dl>
                    <Link className="auth-button auth-button--ghost" to={`/recruiter/interviews/${iv.id}`}>
                      View details
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </>
        )}
      </div>
    </main>
  );
}
