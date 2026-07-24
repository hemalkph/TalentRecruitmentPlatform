import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { PagedResponse } from '../types/job';
import type {
  JobMatch,
  JobRecommendationListItem,
  RankedApplicationListItem,
  RankedApplicationSearchFilters,
  RecommendationSearchFilters,
} from '../types/matching';

// All matching API calls live here. The auth token is read from shared storage and
// passed to the shared API client. Identity and all scores/coverage come from the
// backend — never sent from the client.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildRecommendationQuery(filters: RecommendationSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.minScore !== undefined) params.set('minScore', String(filters.minScore));
  if (filters.organizationId) params.set('organizationId', filters.organizationId);
  if (filters.departmentId) params.set('departmentId', filters.departmentId);
  if (filters.employmentType) params.set('employmentType', filters.employmentType);
  if (filters.workplaceType) params.set('workplaceType', filters.workplaceType);
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

function buildRankedQuery(filters: RankedApplicationSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.status) params.set('status', filters.status);
  if (filters.minScore !== undefined) params.set('minScore', String(filters.minScore));
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const matchingService = {
  // --- Candidate ---
  getJobMatch(jobId: string): Promise<JobMatch> {
    return apiRequest<JobMatch>(`/api/jobs/${jobId}/match`, { token: authToken() });
  },

  getRecommendations(
    filters: RecommendationSearchFilters = {},
  ): Promise<PagedResponse<JobRecommendationListItem>> {
    return apiRequest<PagedResponse<JobRecommendationListItem>>(
      `/api/candidates/me/recommendations${buildRecommendationQuery(filters)}`,
      { token: authToken() },
    );
  },

  // --- Recruiter ---
  getRankedApplications(
    jobId: string,
    filters: RankedApplicationSearchFilters = {},
  ): Promise<PagedResponse<RankedApplicationListItem>> {
    return apiRequest<PagedResponse<RankedApplicationListItem>>(
      `/api/recruiter/jobs/${jobId}/ranked-applications${buildRankedQuery(filters)}`,
      { token: authToken() },
    );
  },
};
