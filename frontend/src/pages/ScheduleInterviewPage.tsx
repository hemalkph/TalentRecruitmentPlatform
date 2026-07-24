import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import { InterviewForm } from '../components/InterviewForm';
import type { InterviewFormValues } from '../components/InterviewForm';
import type { HiringManagerSummary } from '../types/interview';

export function ScheduleInterviewPage() {
  const { applicationId } = useParams<{ applicationId: string }>();
  const navigate = useNavigate();

  const [managers, setManagers] = useState<HiringManagerSummary[]>([]);
  const [managerSearch, setManagerSearch] = useState('');
  const [loadingManagers, setLoadingManagers] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [serverError, setServerError] = useState('');

  const loadManagers = useCallback(async (search: string) => {
    setLoadingManagers(true);
    setLoadError('');
    try {
      setManagers(await interviewService.getHiringManagers(search));
    } catch (err) {
      setLoadError(err instanceof ApiError ? err.message : 'Failed to load hiring managers.');
    } finally {
      setLoadingManagers(false);
    }
  }, []);

  useEffect(() => { void loadManagers(''); }, [loadManagers]);

  const submit = async (values: InterviewFormValues) => {
    if (!applicationId) return;
    setServerError('');
    setSubmitting(true);
    try {
      const created = await interviewService.scheduleInterview(applicationId, {
        roundNumber: values.roundNumber,
        title: values.title,
        interviewerUserId: values.interviewerUserId,
        mode: values.mode,
        scheduledStartUtc: values.scheduledStartUtc,
        scheduledEndUtc: values.scheduledEndUtc,
        location: values.location,
        meetingLink: values.meetingLink,
        notes: values.notes,
      });
      navigate(`/recruiter/interviews/${created.id}`);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setServerError('This application was not found, or it is not eligible for scheduling.');
      } else if (err instanceof ApiError && err.status === 409) {
        setServerError(err.message || 'That round number or time slot conflicts with an existing interview.');
      } else {
        setServerError(err instanceof ApiError ? err.message : 'Failed to schedule the interview.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Schedule interview</h1>
          </div>
          {applicationId && (
            <Link className="auth-button auth-button--ghost" to={`/recruiter/applications/${applicationId}/interviews`}>
              Back to interviews
            </Link>
          )}
        </header>

        <section className="candidate-card">
          <label className="auth-field" htmlFor="manager-search">
            <span>Find a hiring manager</span>
            <input
              id="manager-search"
              type="search"
              value={managerSearch}
              onChange={(e) => setManagerSearch(e.target.value)}
              onKeyDown={(e) => { if (e.key === 'Enter') void loadManagers(managerSearch); }}
              placeholder="Search by name or email, then press Enter"
            />
          </label>
          {loadError && <p className="auth-alert" role="alert">{loadError}</p>}
          {loadingManagers ? (
            <p className="auth-status-screen">Loading hiring managers…</p>
          ) : (
            <InterviewForm
              mode="create"
              hiringManagers={managers}
              submitting={submitting}
              submitLabel="Schedule interview"
              serverError={serverError}
              onSubmit={submit}
              onCancel={() => navigate(`/recruiter/applications/${applicationId}/interviews`)}
            />
          )}
        </section>
      </div>
    </main>
  );
}
