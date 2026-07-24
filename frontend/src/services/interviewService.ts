import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { PagedResponse } from '../types/job';
import type {
  CandidateInterviewDetails,
  CandidateInterviewListItem,
  CreateInterviewRequest,
  HiringManagerInterviewDetails,
  HiringManagerInterviewListItem,
  HiringManagerSummary,
  InterviewEvaluation,
  InterviewSearchFilters,
  RecruiterInterviewDetails,
  RecruiterInterviewListItem,
  SubmitInterviewEvaluationRequest,
  UpdateInterviewRequest,
} from '../types/interview';

// All interview/evaluation API calls. The auth token is read from shared storage;
// actor ids (recruiter, candidate, evaluator) are never sent — the backend derives
// them from the JWT.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildQuery(filters: InterviewSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.status) params.set('status', filters.status);
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const interviewService = {
  // --- Recruiter ---
  getHiringManagers(search?: string): Promise<HiringManagerSummary[]> {
    const query = search && search.trim() !== '' ? `?search=${encodeURIComponent(search.trim())}` : '';
    return apiRequest<HiringManagerSummary[]>(`/api/recruiter/hiring-managers${query}`, {
      token: authToken(),
    });
  },

  scheduleInterview(
    applicationId: string,
    request: CreateInterviewRequest,
  ): Promise<RecruiterInterviewDetails> {
    return apiRequest<RecruiterInterviewDetails>(
      `/api/recruiter/applications/${applicationId}/interviews`,
      { method: 'POST', body: request, token: authToken() },
    );
  },

  getApplicationInterviews(applicationId: string): Promise<RecruiterInterviewListItem[]> {
    return apiRequest<RecruiterInterviewListItem[]>(
      `/api/recruiter/applications/${applicationId}/interviews`,
      { token: authToken() },
    );
  },

  getRecruiterInterview(interviewId: string): Promise<RecruiterInterviewDetails> {
    return apiRequest<RecruiterInterviewDetails>(`/api/recruiter/interviews/${interviewId}`, {
      token: authToken(),
    });
  },

  updateInterview(
    interviewId: string,
    request: UpdateInterviewRequest,
  ): Promise<RecruiterInterviewDetails> {
    return apiRequest<RecruiterInterviewDetails>(`/api/recruiter/interviews/${interviewId}`, {
      method: 'PUT',
      body: request,
      token: authToken(),
    });
  },

  cancelInterview(interviewId: string): Promise<RecruiterInterviewDetails> {
    return apiRequest<RecruiterInterviewDetails>(
      `/api/recruiter/interviews/${interviewId}/cancel`,
      { method: 'PATCH', token: authToken() },
    );
  },

  getRecruiterEvaluation(interviewId: string): Promise<InterviewEvaluation> {
    return apiRequest<InterviewEvaluation>(
      `/api/recruiter/interviews/${interviewId}/evaluation`,
      { token: authToken() },
    );
  },

  // --- Candidate ---
  getMyInterviews(
    filters: InterviewSearchFilters = {},
  ): Promise<PagedResponse<CandidateInterviewListItem>> {
    return apiRequest<PagedResponse<CandidateInterviewListItem>>(
      `/api/candidates/me/interviews${buildQuery(filters)}`,
      { token: authToken() },
    );
  },

  getMyInterview(interviewId: string): Promise<CandidateInterviewDetails> {
    return apiRequest<CandidateInterviewDetails>(
      `/api/candidates/me/interviews/${interviewId}`,
      { token: authToken() },
    );
  },

  // --- Hiring Manager ---
  getAssignedInterviews(
    filters: InterviewSearchFilters = {},
  ): Promise<PagedResponse<HiringManagerInterviewListItem>> {
    return apiRequest<PagedResponse<HiringManagerInterviewListItem>>(
      `/api/hiring-manager/interviews${buildQuery(filters)}`,
      { token: authToken() },
    );
  },

  getAssignedInterview(interviewId: string): Promise<HiringManagerInterviewDetails> {
    return apiRequest<HiringManagerInterviewDetails>(
      `/api/hiring-manager/interviews/${interviewId}`,
      { token: authToken() },
    );
  },

  submitEvaluation(
    interviewId: string,
    request: SubmitInterviewEvaluationRequest,
  ): Promise<InterviewEvaluation> {
    return apiRequest<InterviewEvaluation>(
      `/api/hiring-manager/interviews/${interviewId}/evaluation`,
      { method: 'POST', body: request, token: authToken() },
    );
  },

  getAssignedEvaluation(interviewId: string): Promise<InterviewEvaluation> {
    return apiRequest<InterviewEvaluation>(
      `/api/hiring-manager/interviews/${interviewId}/evaluation`,
      { token: authToken() },
    );
  },
};
