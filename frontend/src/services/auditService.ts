import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type { PagedResponse } from '../types/job';
import type { AuditLog, AuditLogSearchFilters } from '../types/audit';

// Administrator audit-log search. The audit log is append-only, so this service
// intentionally exposes read/search only — no create/update/delete operations.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildQuery(filters: AuditLogSearchFilters): string {
  const params = new URLSearchParams();
  if (filters.actorUserId) params.set('actorUserId', filters.actorUserId);
  if (filters.action) params.set('action', filters.action);
  if (filters.entityType) params.set('entityType', filters.entityType);
  if (filters.entityId) params.set('entityId', filters.entityId);
  if (filters.fromUtc) params.set('fromUtc', filters.fromUtc);
  if (filters.toUtc) params.set('toUtc', filters.toUtc);
  if (filters.page !== undefined) params.set('page', String(filters.page));
  if (filters.pageSize !== undefined) params.set('pageSize', String(filters.pageSize));
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const auditService = {
  searchAuditLogs(filters: AuditLogSearchFilters = {}): Promise<PagedResponse<AuditLog>> {
    return apiRequest<PagedResponse<AuditLog>>(`/api/admin/audit-logs${buildQuery(filters)}`, {
      token: authToken(),
    });
  },
};
