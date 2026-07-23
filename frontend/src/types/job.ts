// Job types, mirroring the backend DTOs (camelCase JSON). Backend enums are
// sent/received as readable strings. Education level and skill proficiency are
// shared with the candidate module and reused from there.

import type { EducationLevel, SkillProficiencyLevel } from './candidate';

export type EmploymentType = 'FullTime' | 'PartTime' | 'Contract' | 'Internship' | 'Temporary';

export type WorkplaceType = 'OnSite' | 'Hybrid' | 'Remote';

export type JobStatus = 'Draft' | 'Published' | 'Closed' | 'Archived';

export const EMPLOYMENT_TYPES: EmploymentType[] = [
  'FullTime',
  'PartTime',
  'Contract',
  'Internship',
  'Temporary',
];

export const WORKPLACE_TYPES: WorkplaceType[] = ['OnSite', 'Hybrid', 'Remote'];

export const JOB_STATUSES: JobStatus[] = ['Draft', 'Published', 'Closed', 'Archived'];

/** Human-friendly labels for enum values shown in the UI. */
export const EMPLOYMENT_TYPE_LABELS: Record<EmploymentType, string> = {
  FullTime: 'Full-time',
  PartTime: 'Part-time',
  Contract: 'Contract',
  Internship: 'Internship',
  Temporary: 'Temporary',
};

export const WORKPLACE_TYPE_LABELS: Record<WorkplaceType, string> = {
  OnSite: 'On-site',
  Hybrid: 'Hybrid',
  Remote: 'Remote',
};

export interface JobSkillRequest {
  skillName: string;
  minimumProficiencyLevel: SkillProficiencyLevel;
  minimumYearsExperience: number;
  isRequired: boolean;
}

export interface JobSkillResponse {
  skillId: string;
  skillName: string;
  minimumProficiencyLevel: SkillProficiencyLevel;
  minimumYearsExperience: number;
  isRequired: boolean;
}

export interface CreateJobRequest {
  organizationId: string;
  departmentId: string;
  title: string;
  description: string;
  responsibilities: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  minimumYearsExperience: number;
  minimumEducationLevel: EducationLevel;
  salaryMinimum: number | null;
  salaryMaximum: number | null;
  currency: string | null;
  applicationDeadlineUtc: string | null;
  requiredSkills: JobSkillRequest[];
}

export type UpdateJobRequest = CreateJobRequest;

export interface RecruiterJobResponse {
  id: string;
  organizationId: string;
  organizationName: string;
  departmentId: string;
  departmentName: string;
  title: string;
  description: string;
  responsibilities: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  status: JobStatus;
  minimumYearsExperience: number;
  minimumEducationLevel: EducationLevel;
  salaryMinimum: number | null;
  salaryMaximum: number | null;
  currency: string | null;
  applicationDeadlineUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedAtUtc: string | null;
  closedAtUtc: string | null;
  requiredSkills: JobSkillResponse[];
}

export interface PublishedJobListItem {
  id: string;
  title: string;
  organizationName: string;
  departmentName: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  minimumYearsExperience: number;
  salaryMinimum: number | null;
  salaryMaximum: number | null;
  currency: string | null;
  applicationDeadlineUtc: string | null;
  publishedAtUtc: string | null;
}

export interface PublishedJobDetails {
  id: string;
  organizationName: string;
  departmentName: string;
  title: string;
  description: string;
  responsibilities: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  minimumYearsExperience: number;
  minimumEducationLevel: EducationLevel;
  salaryMinimum: number | null;
  salaryMaximum: number | null;
  currency: string | null;
  applicationDeadlineUtc: string | null;
  publishedAtUtc: string | null;
  requiredSkills: JobSkillResponse[];
}

export interface JobSearchFilters {
  search?: string;
  organizationId?: string;
  departmentId?: string;
  employmentType?: EmploymentType;
  workplaceType?: WorkplaceType;
  maxYearsExperience?: number;
  page?: number;
  pageSize?: number;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
