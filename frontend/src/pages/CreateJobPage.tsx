import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { JobForm } from '../components/JobForm';
import { jobService } from '../services/jobService';
import { organizationService } from '../services/organizationService';
import { ApiError } from '../services/apiClient';
import type { CreateJobRequest } from '../types/job';
import type { Organization } from '../types/organization';

export function CreateJobPage() {
  const navigate = useNavigate();
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const orgs = await organizationService.listOrganizations();
        if (active) setOrganizations(orgs);
      } catch (error) {
        if (active) setLoadError(error instanceof ApiError ? error.message : 'Failed to load organizations.');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, []);

  const handleSubmit = async (payload: CreateJobRequest) => {
    setFormError('');
    setSubmitting(true);
    try {
      await jobService.createJob(payload);
      navigate('/recruiter/jobs', { replace: true });
    } catch (error) {
      setFormError(error instanceof ApiError ? error.message : 'Failed to create the job.');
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
            <h1 className="dashboard-title">Create job</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/recruiter/jobs">
            Back to my jobs
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading…</p>
        ) : loadError ? (
          <p className="auth-alert" role="alert">{loadError}</p>
        ) : (
          <section className="candidate-card">
            <JobForm
              organizations={organizations}
              initialJob={null}
              submitting={submitting}
              formError={formError}
              submitLabel="Create draft job"
              onSubmit={handleSubmit}
            />
          </section>
        )}
      </div>
    </main>
  );
}
