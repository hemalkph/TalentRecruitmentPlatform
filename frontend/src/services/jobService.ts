import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type {
  CreateJobRequest,
  JobSearchFilters,
  PagedResponse,
  PublishedJobDetails,
  PublishedJobListItem,
  RecruiterJobResponse,
  UpdateJobRequest,
} from '../types/job';

// All job API calls live here. The auth token is read from the shared token
// storage and passed to the shared API client. The recruiter id is never sent —
// the backend derives it from the JWT.
function authToken(): string | null {
  return tokenStorage.get();
}

/** Builds a query string from the search filters, omitting empty values. */
function buildJobQuery(filters: JobSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.organizationId) params.set('organizationId', filters.organizationId);
  if (filters.departmentId) params.set('departmentId', filters.departmentId);
  if (filters.employmentType) params.set('employmentType', filters.employmentType);
  if (filters.workplaceType) params.set('workplaceType', filters.workplaceType);
  if (filters.maxYearsExperience !== undefined) {
    params.set('maxYearsExperience', String(filters.maxYearsExperience));
  }
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const jobService = {
  // --- Recruiter (own jobs) ---
  listMyJobs(): Promise<RecruiterJobResponse[]> {
    return apiRequest<RecruiterJobResponse[]>('/api/recruiter/jobs', { token: authToken() });
  },

  getMyJob(id: string): Promise<RecruiterJobResponse> {
    return apiRequest<RecruiterJobResponse>(`/api/recruiter/jobs/${id}`, { token: authToken() });
  },

  createJob(payload: CreateJobRequest): Promise<RecruiterJobResponse> {
    return apiRequest<RecruiterJobResponse>('/api/recruiter/jobs', {
      method: 'POST',
      body: payload,
      token: authToken(),
    });
  },

  updateJob(id: string, payload: UpdateJobRequest): Promise<RecruiterJobResponse> {
    return apiRequest<RecruiterJobResponse>(`/api/recruiter/jobs/${id}`, {
      method: 'PUT',
      body: payload,
      token: authToken(),
    });
  },

  publishJob(id: string): Promise<RecruiterJobResponse> {
    return apiRequest<RecruiterJobResponse>(`/api/recruiter/jobs/${id}/publish`, {
      method: 'PATCH',
      token: authToken(),
    });
  },

  closeJob(id: string): Promise<RecruiterJobResponse> {
    return apiRequest<RecruiterJobResponse>(`/api/recruiter/jobs/${id}/close`, {
      method: 'PATCH',
      token: authToken(),
    });
  },

  archiveJob(id: string): Promise<void> {
    return apiRequest<void>(`/api/recruiter/jobs/${id}`, {
      method: 'DELETE',
      token: authToken(),
    });
  },

  // --- Published browsing (any authenticated user) ---
  browseJobs(filters: JobSearchFilters): Promise<PagedResponse<PublishedJobListItem>> {
    return apiRequest<PagedResponse<PublishedJobListItem>>(`/api/jobs${buildJobQuery(filters)}`, {
      token: authToken(),
    });
  },

  getPublishedJob(id: string): Promise<PublishedJobDetails> {
    return apiRequest<PublishedJobDetails>(`/api/jobs/${id}`, { token: authToken() });
  },
};
