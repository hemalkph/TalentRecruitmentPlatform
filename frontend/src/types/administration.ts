// Administrator user-management types, mirroring the backend DTOs (camelCase JSON).
// Only safe administrative fields are ever modelled — never Identity security data.

export const MANAGEABLE_ROLES = [
  'Candidate',
  'Recruiter',
  'HiringManager',
  'Administrator',
] as const;

export type ManageableRole = (typeof MANAGEABLE_ROLES)[number];

export const ROLE_LABELS: Record<string, string> = {
  Candidate: 'Candidate',
  Recruiter: 'Recruiter',
  HiringManager: 'Hiring Manager',
  Administrator: 'Administrator',
};

/** Human label for a role name, falling back to the raw value. */
export function roleLabel(role: string): string {
  return ROLE_LABELS[role] ?? role;
}

export interface AdminUserListItem {
  userId: string;
  fullName: string;
  email: string;
  roles: string[];
  isActive: boolean;
  isLockedOut: boolean;
  createdAtUtc: string;
  hasCandidateProfile: boolean;
  jobsCreatedCount: number;
  assignedInterviewsCount: number;
}

export interface AdminUserDetails {
  userId: string;
  fullName: string;
  email: string;
  roles: string[];
  isActive: boolean;
  isLockedOut: boolean;
  createdAtUtc: string;
  hasCandidateProfile: boolean;
  jobsCreatedCount: number;
  assignedInterviewsCount: number;
}

export interface RoleSummary {
  name: string;
  userCount: number;
}

export interface UpdateUserStatusRequest {
  isActive: boolean;
}

export interface UpdateUserRoleRequest {
  role: string;
}

export interface AdminUserSearchFilters {
  search?: string;
  role?: string;
  /** true = active only, false = inactive only, undefined = all. */
  isActive?: boolean;
  page?: number;
  pageSize?: number;
}
