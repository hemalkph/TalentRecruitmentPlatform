import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { PagedResponse } from '../types/job';
import type {
  AdminUserDetails,
  AdminUserListItem,
  AdminUserSearchFilters,
  RoleSummary,
  UpdateUserRoleRequest,
  UpdateUserStatusRequest,
} from '../types/administration';

// Administrator user-management calls. The token is read from shared storage; the
// acting administrator id comes from the JWT and is never sent in a body.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildQuery(filters: AdminUserSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.search && filters.search.trim() !== '') params.set('search', filters.search.trim());
  if (filters.role) params.set('role', filters.role);
  if (filters.isActive !== undefined) params.set('isActive', String(filters.isActive));
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const administrationService = {
  getUsers(filters: AdminUserSearchFilters = {}): Promise<PagedResponse<AdminUserListItem>> {
    return apiRequest<PagedResponse<AdminUserListItem>>(`/api/admin/users${buildQuery(filters)}`, {
      token: authToken(),
    });
  },

  getRoles(): Promise<RoleSummary[]> {
    return apiRequest<RoleSummary[]>('/api/admin/roles', { token: authToken() });
  },

  getUser(userId: string): Promise<AdminUserDetails> {
    return apiRequest<AdminUserDetails>(`/api/admin/users/${userId}`, { token: authToken() });
  },

  setUserStatus(userId: string, request: UpdateUserStatusRequest): Promise<AdminUserDetails> {
    return apiRequest<AdminUserDetails>(`/api/admin/users/${userId}/status`, {
      method: 'PATCH',
      body: request,
      token: authToken(),
    });
  },

  setUserRole(userId: string, request: UpdateUserRoleRequest): Promise<AdminUserDetails> {
    return apiRequest<AdminUserDetails>(`/api/admin/users/${userId}/role`, {
      method: 'PATCH',
      body: request,
      token: authToken(),
    });
  },
};
