import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { jobService } from '../services/jobService';
import { applicationService } from '../services/applicationService';
import { ApiError } from '../services/apiClient';
import type { PublishedJobDetails } from '../types/job';

const MAX_COVER_LETTER = 3000;

export function ApplyToJobPage() {
  const { jobId } = useParams<{ jobId: string }>();
  const navigate = useNavigate();

  const [job, setJob] = useState<PublishedJobDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [coverLetter, setCoverLetter] = useState('');
  const [fieldError, setFieldError] = useState('');
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (!jobId) return;
    let active = true;
    (async () => {
      try {
        const details = await jobService.getPublishedJob(jobId);
        if (active) setJob(details);
      } catch (err) {
        if (!active) return;
        setLoadError(
          err instanceof ApiError && err.status === 404
            ? 'This job is no longer open for applications.'
            : err instanceof ApiError ? err.message : 'Failed to load the job.',
        );
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [jobId]);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setFieldError('');
    setFormError('');

    if (coverLetter.length > MAX_COVER_LETTER) {
      setFieldError(`Cover letter must be ${MAX_COVER_LETTER} characters or fewer.`);
      return;
    }
    if (!jobId) return;

    setSubmitting(true);
    try {
      await applicationService.applyToJob(jobId, {
        coverLetter: coverLetter.trim() === '' ? null : coverLetter.trim(),
      });
      navigate('/candidate/applications', { replace: true });
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setFormError('You have already applied to this job.');
      } else if (err instanceof ApiError && err.status === 400) {
        setFormError('Create a candidate profile before applying.');
      } else if (err instanceof ApiError && err.status === 404) {
        setFormError('This job is no longer open for applications.');
      } else {
        setFormError(err instanceof ApiError ? err.message : 'Failed to submit your application.');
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
            <h1 className="dashboard-title">Apply for this job</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to={jobId ? `/jobs/${jobId}` : '/jobs'}>
            Back to job
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading…</p>
        ) : loadError ? (
          <p className="auth-alert" role="alert">{loadError}</p>
        ) : job ? (
          <section className="candidate-card">
            <div className="job-details__head">
              <h2 className="job-details__title">{job.title}</h2>
              <p className="job-card__org">{job.organizationName} · {job.departmentName}</p>
            </div>

            <form className="auth-form" onSubmit={handleSubmit} noValidate>
              {formError && <p className="auth-alert" role="alert">{formError}</p>}

              <label className="auth-field">
                <span>Cover letter (optional)</span>
                <textarea
                  rows={8}
                  value={coverLetter}
                  maxLength={MAX_COVER_LETTER}
                  onChange={(e) => setCoverLetter(e.target.value)}
                  disabled={submitting}
                  placeholder="Tell the recruiter why you're a great fit…"
                />
                <span className="app-char-count">
                  {coverLetter.length} / {MAX_COVER_LETTER}
                </span>
                {fieldError && <span className="auth-field__error">{fieldError}</span>}
              </label>

              <div className="job-topbar-actions">
                <button type="submit" className="auth-button" disabled={submitting}>
                  {submitting ? 'Submitting…' : 'Submit application'}
                </button>
                <Link className="auth-button auth-button--ghost" to={`/jobs/${jobId}`}>
                  Cancel
                </Link>
              </div>
            </form>
          </section>
        ) : null}
      </div>
    </main>
  );
}
