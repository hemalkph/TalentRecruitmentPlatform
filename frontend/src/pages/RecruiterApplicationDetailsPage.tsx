import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { applicationService } from '../services/applicationService';
import { ApiError } from '../services/apiClient';
import { ApplicationStatusTimeline } from '../components/ApplicationStatusTimeline';
import { APPLICATION_STATUS_LABELS, RECRUITER_NEXT_STATUSES } from '../types/application';
import type { ApplicationStatus, RecruiterApplicationDetails } from '../types/application';
import { formatDate } from '../utils/jobFormat';

export function RecruiterApplicationDetailsPage() {
  const { applicationId } = useParams<{ applicationId: string }>();
  const [app, setApp] = useState<RecruiterApplicationDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [nextStatus, setNextStatus] = useState<ApplicationStatus | ''>('');
  const [note, setNote] = useState('');
  const [updateError, setUpdateError] = useState('');
  const [updating, setUpdating] = useState(false);

  const load = useCallback(async () => {
    if (!applicationId) return;
    setError('');
    try {
      const details = await applicationService.getRecruiterApplication(applicationId);
      setApp(details);
      setNextStatus('');
      setNote('');
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setError('This application was not found, or you do not have access to it.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load the application.');
      }
    } finally {
      setLoading(false);
    }
  }, [applicationId]);

  useEffect(() => { void load(); }, [load]);

  const submitStatus = async () => {
    if (!applicationId || !nextStatus) return;
    setUpdateError('');
    setUpdating(true);
    try {
      const updated = await applicationService.updateApplicationStatus(applicationId, {
        status: nextStatus,
        note: note.trim() === '' ? null : note.trim(),
      });
      setApp(updated);
      setNextStatus('');
      setNote('');
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setUpdateError('That status change is not allowed from the current status.');
        await load();
      } else {
        setUpdateError(err instanceof ApiError ? err.message : 'Failed to update the status.');
      }
    } finally {
      setUpdating(false);
    }
  };

  const nextOptions = app ? RECRUITER_NEXT_STATUSES[app.status] : [];

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Applicant details</h1>
          </div>
          {app && (
            <div className="candidate-topbar__actions">
              <Link className="auth-button auth-button--ghost" to={`/recruiter/applications/${app.id}/interviews`}>
                Interviews
              </Link>
              <Link className="auth-button auth-button--ghost" to={`/recruiter/jobs/${app.jobPostingId}/applications`}>
                Back to applicants
              </Link>
            </div>
          )}
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading application…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : app ? (
          <>
            <section className="candidate-card job-details">
              <div className="app-details__head">
                <div className="job-details__head">
                  <h2 className="job-details__title">{app.candidateName || 'Candidate'}</h2>
                  <p className="job-card__org">{app.candidateHeadline || '—'}</p>
                </div>
                <span className={`app-badge app-badge--${app.status.toLowerCase()}`}>
                  {APPLICATION_STATUS_LABELS[app.status]}
                </span>
              </div>

              <dl className="job-details__facts">
                <div><dt>Applied for</dt><dd>{app.jobTitle}</dd></div>
                <div><dt>Location</dt><dd>{app.candidateLocation || '—'}</dd></div>
                <div><dt>Experience</dt><dd>{app.candidateYearsOfExperience}+ years</dd></div>
                <div><dt>Education</dt><dd>{app.candidateEducationLevel}</dd></div>
                <div><dt>Applied</dt><dd>{formatDate(app.appliedAtUtc)}</dd></div>
                <div><dt>Last updated</dt><dd>{formatDate(app.updatedAtUtc)}</dd></div>
              </dl>

              {app.candidateProfessionalSummary && (
                <div className="job-details__section">
                  <h3 className="candidate-section-title">Candidate summary</h3>
                  <p className="job-details__text">{app.candidateProfessionalSummary}</p>
                </div>
              )}

              <div className="job-details__section">
                <h3 className="candidate-section-title">Cover letter</h3>
                {app.coverLetter
                  ? <p className="job-details__text">{app.coverLetter}</p>
                  : <p className="candidate-empty">No cover letter was submitted.</p>}
              </div>
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Update status</h3>
              {nextOptions.length === 0 ? (
                <p className="candidate-empty">
                  This application is {APPLICATION_STATUS_LABELS[app.status].toLowerCase()} — no further status changes are available.
                </p>
              ) : (
                <div className="app-status-update">
                  {updateError && <p className="auth-alert" role="alert">{updateError}</p>}
                  <label className="auth-field">
                    <span>New status</span>
                    <select
                      value={nextStatus}
                      onChange={(e) => setNextStatus(e.target.value as ApplicationStatus | '')}
                      disabled={updating}
                    >
                      <option value="">Select a status…</option>
                      {nextOptions.map((s) => (
                        <option key={s} value={s}>{APPLICATION_STATUS_LABELS[s]}</option>
                      ))}
                    </select>
                  </label>
                  <label className="auth-field">
                    <span>Note (optional)</span>
                    <textarea
                      rows={3}
                      value={note}
                      maxLength={1000}
                      onChange={(e) => setNote(e.target.value)}
                      disabled={updating}
                    />
                  </label>
                  <button
                    type="button"
                    className="auth-button"
                    onClick={submitStatus}
                    disabled={updating || !nextStatus}
                  >
                    {updating ? 'Updating…' : 'Update status'}
                  </button>
                </div>
              )}
            </section>

            <section className="candidate-card">
              <h3 className="candidate-section-title">Status history</h3>
              <ApplicationStatusTimeline history={app.statusHistory} />
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
