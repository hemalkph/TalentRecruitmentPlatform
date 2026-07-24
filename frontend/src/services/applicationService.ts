import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { PagedResponse } from '../types/job';
import type {
  ApplicationSearchFilters,
  ApplyToJobRequest,
  CandidateApplicationDetails,
  CandidateApplicationListItem,
  RecruiterApplicationDetails,
  RecruiterApplicationListItem,
  UpdateApplicationStatusRequest,
} from '../types/application';

// All application API calls live here. The auth token is read from the shared
// token storage and passed to the shared API client. Candidate/recruiter ids are
// never sent — the backend derives them from the JWT.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildQuery(filters: ApplicationSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.status) params.set('status', filters.status);
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const applicationService = {
  // --- Candidate ---
  applyToJob(jobId: string, request: ApplyToJobRequest): Promise<CandidateApplicationDetails> {
    return apiRequest<CandidateApplicationDetails>(`/api/jobs/${jobId}/applications`, {
      method: 'POST',
      body: request,
      token: authToken(),
    });
  },

  getMyApplications(
    filters: ApplicationSearchFilters = {},
  ): Promise<PagedResponse<CandidateApplicationListItem>> {
    return apiRequest<PagedResponse<CandidateApplicationListItem>>(
      `/api/candidates/me/applications${buildQuery(filters)}`,
      { token: authToken() },
    );
  },

  getMyApplication(applicationId: string): Promise<CandidateApplicationDetails> {
    return apiRequest<CandidateApplicationDetails>(
      `/api/candidates/me/applications/${applicationId}`,
      { token: authToken() },
    );
  },

  withdrawApplication(applicationId: string): Promise<CandidateApplicationDetails> {
    return apiRequest<CandidateApplicationDetails>(
      `/api/candidates/me/applications/${applicationId}/withdraw`,
      { method: 'PATCH', token: authToken() },
    );
  },

  // --- Recruiter ---
  getJobApplications(
    jobId: string,
    filters: ApplicationSearchFilters = {},
  ): Promise<PagedResponse<RecruiterApplicationListItem>> {
    return apiRequest<PagedResponse<RecruiterApplicationListItem>>(
      `/api/recruiter/jobs/${jobId}/applications${buildQuery(filters)}`,
      { token: authToken() },
    );
  },

  getRecruiterApplication(applicationId: string): Promise<RecruiterApplicationDetails> {
    return apiRequest<RecruiterApplicationDetails>(
      `/api/recruiter/applications/${applicationId}`,
      { token: authToken() },
    );
  },

  updateApplicationStatus(
    applicationId: string,
    request: UpdateApplicationStatusRequest,
  ): Promise<RecruiterApplicationDetails> {
    return apiRequest<RecruiterApplicationDetails>(
      `/api/recruiter/applications/${applicationId}/status`,
      { method: 'PATCH', body: request, token: authToken() },
    );
  },
};
