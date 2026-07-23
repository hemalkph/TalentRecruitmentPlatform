import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type {
  AddCandidateSkillRequest,
  CandidateProfileResponse,
  CandidateSkillResponse,
  SkillSearchResponse,
  UpdateCandidateSkillRequest,
  UpsertCandidateProfileRequest,
} from '../types/candidate';

// All candidate API calls live here. The auth token is read from the shared
// token storage and passed to the shared API client — the backend URL is never
// hardcoded and UserId is never sent.
function authToken(): string | null {
  return tokenStorage.get();
}

export const candidateService = {
  getMyProfile(): Promise<CandidateProfileResponse> {
    return apiRequest<CandidateProfileResponse>('/api/candidates/me/profile', {
      token: authToken(),
    });
  },

  upsertMyProfile(payload: UpsertCandidateProfileRequest): Promise<CandidateProfileResponse> {
    return apiRequest<CandidateProfileResponse>('/api/candidates/me/profile', {
      method: 'PUT',
      body: payload,
      token: authToken(),
    });
  },

  getMySkills(): Promise<CandidateSkillResponse[]> {
    return apiRequest<CandidateSkillResponse[]>('/api/candidates/me/skills', {
      token: authToken(),
    });
  },

  addSkill(payload: AddCandidateSkillRequest): Promise<CandidateSkillResponse> {
    return apiRequest<CandidateSkillResponse>('/api/candidates/me/skills', {
      method: 'POST',
      body: payload,
      token: authToken(),
    });
  },

  updateSkill(skillId: string, payload: UpdateCandidateSkillRequest): Promise<CandidateSkillResponse> {
    return apiRequest<CandidateSkillResponse>(`/api/candidates/me/skills/${skillId}`, {
      method: 'PUT',
      body: payload,
      token: authToken(),
    });
  },

  removeSkill(skillId: string): Promise<void> {
    return apiRequest<void>(`/api/candidates/me/skills/${skillId}`, {
      method: 'DELETE',
      token: authToken(),
    });
  },

  searchSkills(search: string): Promise<SkillSearchResponse[]> {
    const query = encodeURIComponent(search);
    return apiRequest<SkillSearchResponse[]>(`/api/skills?search=${query}`, {
      token: authToken(),
    });
  },
};
