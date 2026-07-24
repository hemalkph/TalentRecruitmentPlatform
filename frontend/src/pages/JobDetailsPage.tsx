import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { jobService } from '../services/jobService';
import { ApiError } from '../services/apiClient';
import { useAuth } from '../contexts/useAuth';
import { EMPLOYMENT_TYPE_LABELS, WORKPLACE_TYPE_LABELS } from '../types/job';
import type { PublishedJobDetails } from '../types/job';
import { formatDate, formatSalary } from '../utils/jobFormat';

export function JobDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const isCandidate = user?.roles.includes('Candidate') ?? false;
  const [job, setJob] = useState<PublishedJobDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      try {
        const details = await jobService.getPublishedJob(id);
        if (active) setJob(details);
      } catch (err) {
        if (!active) return;
        if (err instanceof ApiError && err.status === 404) {
          setError('This job is no longer available.');
        } else {
          setError(err instanceof ApiError ? err.message : 'Failed to load the job.');
        }
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  const requiredSkills = job?.requiredSkills.filter((s) => s.isRequired) ?? [];
  const optionalSkills = job?.requiredSkills.filter((s) => !s.isRequired) ?? [];

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Job details</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/jobs">Back to jobs</Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading job…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : job ? (
          <section className="candidate-card job-details">
            <div className="job-details__head">
              <h2 className="job-details__title">{job.title}</h2>
              <p className="job-card__org">{job.organizationName} · {job.departmentName}</p>
            </div>

            <dl className="job-details__facts">
              <div><dt>Location</dt><dd>{job.location || '—'}</dd></div>
              <div><dt>Employment type</dt><dd>{EMPLOYMENT_TYPE_LABELS[job.employmentType]}</dd></div>
              <div><dt>Workplace type</dt><dd>{WORKPLACE_TYPE_LABELS[job.workplaceType]}</dd></div>
              <div><dt>Minimum experience</dt><dd>{job.minimumYearsExperience}+ years</dd></div>
              <div><dt>Minimum education</dt><dd>{job.minimumEducationLevel}</dd></div>
              <div><dt>Salary</dt><dd>{formatSalary(job.salaryMinimum, job.salaryMaximum, job.currency)}</dd></div>
              <div><dt>Application deadline</dt><dd>{formatDate(job.applicationDeadlineUtc, 'Open')}</dd></div>
              <div><dt>Published</dt><dd>{formatDate(job.publishedAtUtc)}</dd></div>
            </dl>

            <div className="job-details__section">
              <h3 className="candidate-section-title">Description</h3>
              <p className="job-details__text">{job.description}</p>
            </div>

            {job.responsibilities && (
              <div className="job-details__section">
                <h3 className="candidate-section-title">Responsibilities</h3>
                <p className="job-details__text">{job.responsibilities}</p>
              </div>
            )}

            <div className="job-details__section">
              <h3 className="candidate-section-title">Required skills</h3>
              {requiredSkills.length === 0 ? (
                <p className="candidate-empty">No required skills listed.</p>
              ) : (
                <ul className="job-skill-tags">
                  {requiredSkills.map((s) => (
                    <li key={s.skillId} className="job-skill-tag">
                      {s.skillName} · {s.minimumProficiencyLevel} · {s.minimumYearsExperience}+ yr
                    </li>
                  ))}
                </ul>
              )}
            </div>

            {optionalSkills.length > 0 && (
              <div className="job-details__section">
                <h3 className="candidate-section-title">Nice-to-have skills</h3>
                <ul className="job-skill-tags">
                  {optionalSkills.map((s) => (
                    <li key={s.skillId} className="job-skill-tag job-skill-tag--optional">
                      {s.skillName} · {s.minimumProficiencyLevel} · {s.minimumYearsExperience}+ yr
                    </li>
                  ))}
                </ul>
              </div>
            )}

            {/* Matching + applying are candidate-only; the job here is always Published & open. */}
            {isCandidate && (
              <div className="app-actions app-actions--row">
                <Link className="auth-button" to={`/jobs/${job.id}/apply`}>
                  Apply for this job
                </Link>
                <Link className="auth-button auth-button--ghost" to={`/jobs/${job.id}/match`}>
                  View match
                </Link>
              </div>
            )}
          </section>
        ) : null}
      </div>
    </main>
  );
}
