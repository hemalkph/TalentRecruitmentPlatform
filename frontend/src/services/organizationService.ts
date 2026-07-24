import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { Department, Organization } from '../types/organization';

// Organization/department reads. The auth token is read from shared storage and
// passed to the shared API client; the backend URL is never hardcoded.
function authToken(): string | null {
  return tokenStorage.get();
}

export const organizationService = {
  listOrganizations(): Promise<Organization[]> {
    return apiRequest<Organization[]>('/api/organizations', { token: authToken() });
  },

  listDepartments(organizationId: string): Promise<Department[]> {
    return apiRequest<Department[]>(`/api/organizations/${organizationId}/departments`, {
      token: authToken(),
    });
  },
};
