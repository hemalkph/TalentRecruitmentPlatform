import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { jobService } from '../services/jobService';
import { organizationService } from '../services/organizationService';
import { ApiError } from '../services/apiClient';
import {
  EMPLOYMENT_TYPES,
  EMPLOYMENT_TYPE_LABELS,
  WORKPLACE_TYPES,
  WORKPLACE_TYPE_LABELS,
} from '../types/job';
import type {
  EmploymentType,
  JobSearchFilters,
  PagedResponse,
  PublishedJobListItem,
  WorkplaceType,
} from '../types/job';
import type { Department, Organization } from '../types/organization';
import { formatDate } from '../utils/jobFormat';

const PAGE_SIZE = 10;

export function JobsPage() {
  // Filter inputs (pending) — applied to `filters` on submit.
  const [search, setSearch] = useState('');
  const [organizationId, setOrganizationId] = useState('');
  const [departmentId, setDepartmentId] = useState('');
  const [employmentType, setEmploymentType] = useState<EmploymentType | ''>('');
  const [workplaceType, setWorkplaceType] = useState<WorkplaceType | ''>('');
  const [maxExperience, setMaxExperience] = useState('');

  const [filters, setFilters] = useState<JobSearchFilters>({ page: 1, pageSize: PAGE_SIZE });

  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);

  const [data, setData] = useState<PagedResponse<PublishedJobListItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    organizationService.listOrganizations().then(setOrganizations).catch(() => setOrganizations([]));
  }, []);

  // Load departments for the selected organization filter.
  useEffect(() => {
    if (!organizationId) {
      setDepartments([]);
      return;
    }
    let active = true;
    organizationService
      .listDepartments(organizationId)
      .then((list) => { if (active) setDepartments(list); })
      .catch(() => { if (active) setDepartments([]); });
    return () => { active = false; };
  }, [organizationId]);

  // Fetch published jobs whenever the applied filters change.
  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    jobService
      .browseJobs(filters)
      .then((result) => { if (active) setData(result); })
      .catch((err) => {
        if (active) setError(err instanceof ApiError ? err.message : 'Failed to load jobs.');
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [filters]);

  const applyFilters = (event: FormEvent) => {
    event.preventDefault();
    setFilters({
      search: search.trim() || undefined,
      organizationId: organizationId || undefined,
      departmentId: departmentId || undefined,
      employmentType: employmentType || undefined,
      workplaceType: workplaceType || undefined,
      maxYearsExperience: maxExperience.trim() === '' ? undefined : Number(maxExperience),
      page: 1,
      pageSize: PAGE_SIZE,
    });
  };

  const resetFilters = () => {
    setSearch('');
    setOrganizationId('');
    setDepartmentId('');
    setEmploymentType('');
    setWorkplaceType('');
    setMaxExperience('');
    setFilters({ page: 1, pageSize: PAGE_SIZE });
  };

  const goToPage = (page: number) => setFilters((current) => ({ ...current, page }));

  const currentPage = data?.page ?? 1;
  const totalPages = data?.totalPages ?? 0;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Browse jobs</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
        </header>

        <section className="candidate-card">
          <form className="job-filters" onSubmit={applyFilters}>
            <label className="auth-field">
              <span>Search</span>
              <input
                type="text"
                value={search}
                placeholder="Title, description or location"
                onChange={(e) => setSearch(e.target.value)}
              />
            </label>
            <label className="auth-field">
              <span>Organization</span>
              <select
                value={organizationId}
                onChange={(e) => { setOrganizationId(e.target.value); setDepartmentId(''); }}
              >
                <option value="">All organizations</option>
                {organizations.map((org) => (
                  <option key={org.id} value={org.id}>{org.name}</option>
                ))}
              </select>
            </label>
            <label className="auth-field">
              <span>Department</span>
              <select
                value={departmentId}
                onChange={(e) => setDepartmentId(e.target.value)}
                disabled={!organizationId}
              >
                <option value="">All departments</option>
                {departments.map((dept) => (
                  <option key={dept.id} value={dept.id}>{dept.name}</option>
                ))}
              </select>
            </label>
            <label className="auth-field">
              <span>Employment type</span>
              <select
                value={employmentType}
                onChange={(e) => setEmploymentType(e.target.value as EmploymentType | '')}
              >
                <option value="">Any</option>
                {EMPLOYMENT_TYPES.map((t) => (
                  <option key={t} value={t}>{EMPLOYMENT_TYPE_LABELS[t]}</option>
                ))}
              </select>
            </label>
            <label className="auth-field">
              <span>Workplace type</span>
              <select
                value={workplaceType}
                onChange={(e) => setWorkplaceType(e.target.value as WorkplaceType | '')}
              >
                <option value="">Any</option>
                {WORKPLACE_TYPES.map((t) => (
                  <option key={t} value={t}>{WORKPLACE_TYPE_LABELS[t]}</option>
                ))}
              </select>
            </label>
            <label className="auth-field">
              <span>Max. experience required (years)</span>
              <input
                type="number"
                min={0}
                max={60}
                value={maxExperience}
                placeholder="Any"
                onChange={(e) => setMaxExperience(e.target.value)}
              />
            </label>
            <div className="job-filters__actions">
              <button type="submit" className="auth-button">Apply filters</button>
              <button type="button" className="auth-button auth-button--ghost" onClick={resetFilters}>
                Reset
              </button>
            </div>
          </form>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading jobs…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : !data || data.items.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">No published jobs match your filters.</p>
          </section>
        ) : (
          <>
            <ul className="job-list">
              {data.items.map((job) => (
                <li key={job.id} className="job-card">
                  <div className="job-card__head">
                    <h2 className="job-card__title">
                      <Link to={`/jobs/${job.id}`}>{job.title}</Link>
                    </h2>
                    <span className="job-badge job-badge--published">Published</span>
                  </div>
                  <p className="job-card__org">{job.organizationName} · {job.departmentName}</p>
                  <dl className="job-card__meta">
                    <div><dt>Location</dt><dd>{job.location || '—'}</dd></div>
                    <div><dt>Workplace</dt><dd>{WORKPLACE_TYPE_LABELS[job.workplaceType]}</dd></div>
                    <div><dt>Type</dt><dd>{EMPLOYMENT_TYPE_LABELS[job.employmentType]}</dd></div>
                    <div><dt>Experience</dt><dd>{job.minimumYearsExperience}+ yrs</dd></div>
                    <div><dt>Deadline</dt><dd>{formatDate(job.applicationDeadlineUtc, 'Open')}</dd></div>
                  </dl>
                  <div className="job-card__actions">
                    <Link className="auth-button auth-button--ghost" to={`/jobs/${job.id}`}>
                      View details
                    </Link>
                  </div>
                </li>
              ))}
            </ul>

            <nav className="job-pagination" aria-label="Pagination">
              <button
                type="button"
                className="auth-button auth-button--ghost"
                disabled={currentPage <= 1}
                onClick={() => goToPage(currentPage - 1)}
              >
                Previous
              </button>
              <span className="job-pagination__status">
                Page {currentPage} of {Math.max(totalPages, 1)} · {data.totalCount} job(s)
              </span>
              <button
                type="button"
                className="auth-button auth-button--ghost"
                disabled={currentPage >= totalPages}
                onClick={() => goToPage(currentPage + 1)}
              >
                Next
              </button>
            </nav>
          </>
        )}
      </div>
    </main>
  );
}
