import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { JobForm } from '../components/JobForm';
import { jobService } from '../services/jobService';
import { organizationService } from '../services/organizationService';
import { ApiError } from '../services/apiClient';
import type { CreateJobRequest, RecruiterJobResponse } from '../types/job';
import type { Organization } from '../types/organization';

export function EditJobPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [job, setJob] = useState<RecruiterJobResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      try {
        const [orgs, loaded] = await Promise.all([
          organizationService.listOrganizations(),
          jobService.getMyJob(id),
        ]);
        if (!active) return;
        setOrganizations(orgs);
        setJob(loaded);
      } catch (error) {
        if (!active) return;
        if (error instanceof ApiError && error.status === 404) {
          setLoadError('This job was not found, or you do not have access to it.');
        } else {
          setLoadError(error instanceof ApiError ? error.message : 'Failed to load the job.');
        }
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, [id]);

  const handleSubmit = async (payload: CreateJobRequest) => {
    if (!id) return;
    setFormError('');
    setSubmitting(true);
    try {
      await jobService.updateJob(id, payload);
      navigate('/recruiter/jobs', { replace: true });
    } catch (error) {
      setFormError(error instanceof ApiError ? error.message : 'Failed to update the job.');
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
            <h1 className="dashboard-title">Edit job</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/jobs">
            Back to my jobs
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading…</p>
        ) : loadError ? (
          <p className="auth-alert" role="alert">{loadError}</p>
        ) : job ? (
          <section className="candidate-card">
            <JobForm
              organizations={organizations}
              initialJob={job}
              submitting={submitting}
              formError={formError}
              submitLabel="Save changes"
              onSubmit={handleSubmit}
            />
          </section>
        ) : null}
      </div>
    </main>
  );
}
