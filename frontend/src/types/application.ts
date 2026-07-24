// Application types, mirroring the backend DTOs (camelCase JSON). Statuses are
// sent/received as readable strings. Education level, employment/workplace types
// are shared with the candidate/job modules and reused from there.

import type { EducationLevel } from './candidate';
import type { EmploymentType, WorkplaceType } from './job';

export type ApplicationStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'Shortlisted'
  | 'InterviewScheduled'
  | 'Selected'
  | 'Rejected'
  | 'Withdrawn';

export const APPLICATION_STATUS_LABELS: Record<ApplicationStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under review',
  Shortlisted: 'Shortlisted',
  InterviewScheduled: 'Interview scheduled',
  Selected: 'Selected',
  Rejected: 'Rejected',
  Withdrawn: 'Withdrawn',
};

/** Statuses from which no further change is possible. */
export const TERMINAL_STATUSES: ApplicationStatus[] = ['Selected', 'Rejected', 'Withdrawn'];

/** A candidate may withdraw only from a non-terminal status. */
export function canWithdraw(status: ApplicationStatus): boolean {
  return !TERMINAL_STATUSES.includes(status);
}

/**
 * Recruiter-selectable next statuses, matching the backend transition matrix
 * exactly. The backend remains authoritative; this only shapes the UI. Withdrawn
 * is never offered to recruiters.
 */
export const RECRUITER_NEXT_STATUSES: Record<ApplicationStatus, ApplicationStatus[]> = {
  Submitted: ['UnderReview', 'Rejected'],
  UnderReview: ['Shortlisted', 'Rejected'],
  Shortlisted: ['InterviewScheduled', 'Rejected'],
  InterviewScheduled: ['Selected', 'Rejected'],
  Selected: [],
  Rejected: [],
  Withdrawn: [],
};

export interface ApplyToJobRequest {
  coverLetter: string | null;
}

export interface ApplicationStatusHistory {
  id: string;
  fromStatus: ApplicationStatus | null;
  toStatus: ApplicationStatus;
  changedByUserId: string; // present in the API payload; never rendered in the UI
  note: string | null;
  changedAtUtc: string;
}

export interface CandidateApplicationListItem {
  id: string;
  jobPostingId: string;
  jobTitle: string;
  organizationName: string;
  departmentName: string;
  status: ApplicationStatus;
  appliedAtUtc: string;
  updatedAtUtc: string;
}

export interface CandidateApplicationDetails {
  id: string;
  jobPostingId: string;
  jobTitle: string;
  organizationName: string;
  departmentName: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  status: ApplicationStatus;
  coverLetter: string | null;
  appliedAtUtc: string;
  updatedAtUtc: string;
  withdrawnAtUtc: string | null;
  statusHistory: ApplicationStatusHistory[];
}

export interface RecruiterApplicationListItem {
  id: string;
  jobPostingId: string;
  jobTitle: string;
  candidateProfileId: string;
  candidateName: string;
  candidateHeadline: string;
  status: ApplicationStatus;
  appliedAtUtc: string;
  updatedAtUtc: string;
}

export interface RecruiterApplicationDetails {
  id: string;
  jobPostingId: string;
  jobTitle: string;
  candidateProfileId: string;
  candidateName: string;
  candidateHeadline: string;
  candidateProfessionalSummary: string;
  candidateLocation: string;
  candidateYearsOfExperience: number;
  candidateEducationLevel: EducationLevel;
  status: ApplicationStatus;
  coverLetter: string | null;
  appliedAtUtc: string;
  updatedAtUtc: string;
  withdrawnAtUtc: string | null;
  statusHistory: ApplicationStatusHistory[];
}

export interface UpdateApplicationStatusRequest {
  status: ApplicationStatus;
  note: string | null;
}

export interface ApplicationSearchFilters {
  status?: ApplicationStatus;
  page?: number;
  pageSize?: number;
}
