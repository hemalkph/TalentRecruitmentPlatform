import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { matchingService } from '../services/matchingService';
import { organizationService } from '../services/organizationService';
import { ApiError } from '../services/apiClient';
import {
  EMPLOYMENT_TYPES,
  EMPLOYMENT_TYPE_LABELS,
  WORKPLACE_TYPES,
  WORKPLACE_TYPE_LABELS,
} from '../types/job';
import type { EmploymentType, PagedResponse, WorkplaceType } from '../types/job';
import type { JobRecommendationListItem, RecommendationSearchFilters } from '../types/matching';
import type { Department, Organization } from '../types/organization';

const PAGE_SIZE = 10;

export function CandidateRecommendationsPage() {
  const [search, setSearch] = useState('');
  const [minScore, setMinScore] = useState('');
  const [organizationId, setOrganizationId] = useState('');
  const [departmentId, setDepartmentId] = useState('');
  const [employmentType, setEmploymentType] = useState<EmploymentType | ''>('');
  const [workplaceType, setWorkplaceType] = useState<WorkplaceType | ''>('');

  const [filters, setFilters] = useState<RecommendationSearchFilters>({ page: 1, pageSize: PAGE_SIZE });
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);

  const [data, setData] = useState<PagedResponse<JobRecommendationListItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    organizationService.listOrganizations().then(setOrganizations).catch(() => setOrganizations([]));
  }, []);

  useEffect(() => {
    if (!organizationId) { setDepartments([]); return; }
    let active = true;
    organizationService.listDepartments(organizationId)
      .then((list) => { if (active) setDepartments(list); })
      .catch(() => { if (active) setDepartments([]); });
    return () => { active = false; };
  }, [organizationId]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    matchingService.getRecommendations(filters)
      .then((result) => { if (active) setData(result); })
      .catch((err) => {
        if (active) setError(err instanceof ApiError ? err.message : 'Failed to load recommendations.');
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [filters]);

  const applyFilters = (event: FormEvent) => {
    event.preventDefault();
    setFilters({
      search: search.trim() || undefined,
      minScore: minScore.trim() === '' ? undefined : Number(minScore),
      organizationId: organizationId || undefined,
      departmentId: departmentId || undefined,
      employmentType: employmentType || undefined,
      workplaceType: workplaceType || undefined,
      page: 1,
      pageSize: PAGE_SIZE,
    });
  };

  const resetFilters = () => {
    setSearch(''); setMinScore(''); setOrganizationId(''); setDepartmentId('');
    setEmploymentType(''); setWorkplaceType('');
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
            <h1 className="dashboard-title">Recommended jobs</h1>
          </div>
          <div className="job-topbar-actions">
            <Link className="auth-button auth-button--ghost" to="/jobs">Browse all jobs</Link>
            <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
          </div>
        </header>

        <p className="candidate-empty">
          Rule-based, weighted matches from your profile skills — highest matches first. Not an AI score.
        </p>

        <section className="candidate-card">
          <form className="job-filters" onSubmit={applyFilters}>
            <label className="auth-field">
              <span>Search</span>
              <input type="text" value={search} placeholder="Title, description or location"
                onChange={(e) => setSearch(e.target.value)} />
            </label>
            <label className="auth-field">
              <span>Minimum match score</span>
              <input type="number" min={0} max={100} value={minScore} placeholder="Any"
                onChange={(e) => setMinScore(e.target.value)} />
            </label>
            <label className="auth-field">
              <span>Organization</span>
              <select value={organizationId}
                onChange={(e) => { setOrganizationId(e.target.value); setDepartmentId(''); }}>
                <option value="">All organizations</option>
                {organizations.map((o) => <option key={o.id} value={o.id}>{o.name}</option>)}
              </select>
            </label>
            <label className="auth-field">
              <span>Department</span>
              <select value={departmentId} onChange={(e) => setDepartmentId(e.target.value)} disabled={!organizationId}>
                <option value="">All departments</option>
                {departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
              </select>
            </label>
            <label className="auth-field">
              <span>Employment type</span>
              <select value={employmentType} onChange={(e) => setEmploymentType(e.target.value as EmploymentType | '')}>
                <option value="">Any</option>
                {EMPLOYMENT_TYPES.map((t) => <option key={t} value={t}>{EMPLOYMENT_TYPE_LABELS[t]}</option>)}
              </select>
            </label>
            <label className="auth-field">
              <span>Workplace type</span>
              <select value={workplaceType} onChange={(e) => setWorkplaceType(e.target.value as WorkplaceType | '')}>
                <option value="">Any</option>
                {WORKPLACE_TYPES.map((t) => <option key={t} value={t}>{WORKPLACE_TYPE_LABELS[t]}</option>)}
              </select>
            </label>
            <div className="job-filters__actions">
              <button type="submit" className="auth-button">Apply filters</button>
              <button type="button" className="auth-button auth-button--ghost" onClick={resetFilters}>Reset</button>
            </div>
          </form>
        </section>

        {loading ? (
          <p className="auth-status-screen">Finding your matches…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : !data || data.items.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              No recommendations match your filters. Add skills to your candidate profile, or relax the
              minimum score, to see more matches.
            </p>
          </section>
        ) : (
          <>
            <ul className="job-list">
              {data.items.map((rec) => (
                <li key={rec.jobPostingId} className="job-card">
                  <div className="job-card__head">
                    <h2 className="job-card__title">
                      <Link to={`/jobs/${rec.jobPostingId}`}>{rec.jobTitle}</Link>
                    </h2>
                    <div className="match-scores match-scores--compact">
                      <span className="match-chip">Match score {rec.score}%</span>
                      <span className="match-chip match-chip--muted">Coverage {rec.requiredSkillCoveragePercentage}%</span>
                    </div>
                  </div>
                  <p className="job-card__org">{rec.organizationName} · {rec.departmentName}</p>
                  <dl className="job-card__meta">
                    <div><dt>Type</dt><dd>{EMPLOYMENT_TYPE_LABELS[rec.employmentType]}</dd></div>
                    <div><dt>Workplace</dt><dd>{WORKPLACE_TYPE_LABELS[rec.workplaceType]}</dd></div>
                    <div><dt>Skills</dt><dd>{rec.matchedSkillSummary}</dd></div>
                  </dl>
                  {rec.missingRequiredSkills.length > 0 && (
                    <p className="match-missing">
                      Missing required: {rec.missingRequiredSkills.join(', ')}
                    </p>
                  )}
                  <div className="job-card__actions">
                    <Link className="auth-button auth-button--ghost" to={`/jobs/${rec.jobPostingId}`}>View details</Link>
                    <Link className="auth-button" to={`/jobs/${rec.jobPostingId}/match`}>View match</Link>
                  </div>
                </li>
              ))}
            </ul>

            <nav className="job-pagination" aria-label="Pagination">
              <button type="button" className="auth-button auth-button--ghost" disabled={currentPage <= 1}
                onClick={() => goToPage(currentPage - 1)}>Previous</button>
              <span className="job-pagination__status">
                Page {currentPage} of {Math.max(totalPages, 1)} · {data.totalCount} recommendation(s)
              </span>
              <button type="button" className="auth-button auth-button--ghost" disabled={currentPage >= totalPages}
                onClick={() => goToPage(currentPage + 1)}>Next</button>
            </nav>
          </>
        )}
      </div>
    </main>
  );
}
