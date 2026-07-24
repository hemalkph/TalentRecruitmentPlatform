import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewForm } from '../components/InterviewForm';
import type { InterviewFormValues } from '../components/InterviewForm';
import type { HiringManagerSummary, RecruiterInterviewDetails } from '../types/interview';

export function EditInterviewPage() {
  const { interviewId } = useParams<{ interviewId: string }>();
  const navigate = useNavigate();

  const [interview, setInterview] = useState<RecruiterInterviewDetails | null>(null);
  const [managers, setManagers] = useState<HiringManagerSummary[]>([]);
  const [managerSearch, setManagerSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [serverError, setServerError] = useState('');

  const loadManagers = useCallback(async (search: string) => {
    try {
      setManagers(await interviewService.getHiringManagers(search));
    } catch {
      // Non-fatal: the currently assigned manager stays selectable in the form.
    }
  }, []);

  const load = useCallback(async () => {
    if (!interviewId) return;
    setLoading(true);
    setError('');
    try {
      const [details] = await Promise.all([
        interviewService.getRecruiterInterview(interviewId),
        loadManagers(''),
      ]);
      setInterview(details);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This interview was not found, or you do not have access to it.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the interview.');
      }
    } finally {
      setLoading(false);
    }
  }, [interviewId, loadManagers]);

  useEffect(() => { void load(); }, [load]);

  const submit = async (values: InterviewFormValues) => {
    if (!interviewId) return;
    setServerError('');
    setSubmitting(true);
    try {
      const updated = await interviewService.updateInterview(interviewId, {
        title: values.title,
        interviewerUserId: values.interviewerUserId,
        mode: values.mode,
        scheduledStartUtc: values.scheduledStartUtc,
        scheduledEndUtc: values.scheduledEndUtc,
        location: values.location,
        meetingLink: values.meetingLink,
        notes: values.notes,
      });
      navigate(`/recruiter/interviews/${updated.id}`);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setServerError('This interview was not found, or you do not have access to it.');
      } else if (err instanceof ApiError && err.status === 409) {
        setServerError(err.message || 'That time slot conflicts with an existing interview, or the interview can no longer be edited.');
      } else {
        setServerError(err instanceof ApiError ? err.message : 'Failed to update the interview.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  const editable = interview?.status === 'Scheduled';

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Edit interview</h1>
          </div>
          {interviewId && (
            <Link className="auth-button auth-button--ghost" to={`/recruiter/interviews/${interviewId}`}>
              Back to interview
            </Link>
          )}
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading interview…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : interview && !editable ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              This interview is {interview.status.toLowerCase()} and can no longer be edited.
            </p>
          </section>
        ) : interview ? (
          <section className="candidate-card">
            <label className="auth-field" htmlFor="manager-search">
              <span>Find a different hiring manager (optional)</span>
              <input
                id="manager-search"
                type="search"
                value={managerSearch}
                onChange={(e) => setManagerSearch(e.target.value)}
                onKeyDown={(e) => { if (e.key === 'Enter') void loadManagers(managerSearch); }}
                placeholder="Search by name or email, then press Enter"
              />
            </label>
            <InterviewForm
              mode="edit"
              hiringManagers={managers}
              submitting={submitting}
              submitLabel="Save changes"
              serverError={serverError}
              initial={{
                roundNumber: interview.roundNumber,
                title: interview.title,
                interviewerUserId: interview.hiringManagerUserId,
                mode: interview.mode,
                scheduledStartUtc: interview.scheduledStartUtc,
                scheduledEndUtc: interview.scheduledEndUtc,
                location: interview.location,
                meetingLink: interview.meetingLink,
                notes: interview.notes,
              }}
              onSubmit={submit}
              onCancel={() => navigate(`/recruiter/interviews/${interview.id}`)}
            />
          </section>
        ) : null}
      </div>
    </main>
  );
}
