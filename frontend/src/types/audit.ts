// Audit-log types, mirroring the backend DTOs (camelCase JSON). The audit log is
// append-only: there are no create/update/delete shapes here, only read + filters.

export interface AuditLog {
  id: string;
  actorUserId: string | null;
  actorName: string;
  actorEmail: string | null;
  action: string;
  entityType: string;
  entityId: string | null;
  description: string;
  /** Small, safe contextual JSON (previous/new status, role, round number, …). */
  metadataJson: string | null;
  createdAtUtc: string;
}

/** Human labels for the audit actions the backend records. */
export const AUDIT_ACTION_LABELS: Record<string, string> = {
  UserDeactivated: 'User deactivated',
  UserReactivated: 'User reactivated',
  UserRoleChanged: 'User role changed',
  JobCreated: 'Job created',
  JobUpdated: 'Job updated',
  JobPublished: 'Job published',
  JobClosed: 'Job closed',
  JobArchived: 'Job archived',
  ApplicationSubmitted: 'Application submitted',
  ApplicationWithdrawn: 'Application withdrawn',
  ApplicationStatusChanged: 'Application status changed',
  InterviewScheduled: 'Interview scheduled',
  InterviewUpdated: 'Interview updated',
  InterviewCancelled: 'Interview cancelled',
  InterviewEvaluationSubmitted: 'Evaluation submitted',
};

/** The entity types the backend attaches to audit records. */
export const AUDIT_ENTITY_TYPES = [
  'User',
  'Job',
  'Application',
  'Interview',
  'InterviewEvaluation',
] as const;

export function auditActionLabel(action: string): string {
  return AUDIT_ACTION_LABELS[action] ?? action;
}

export interface AuditLogSearchFilters {
  actorUserId?: string;
  action?: string;
  entityType?: string;
  entityId?: string;
  fromUtc?: string;
  toUtc?: string;
  page?: number;
  pageSize?: number;
}
