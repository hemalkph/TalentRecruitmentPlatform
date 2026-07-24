// Matching types, mirroring the backend DTOs (camelCase JSON). Scores and coverage
// are computed by the backend and only read here — never sent. Employment/workplace
// types and application status are reused from the existing modules.

import type { EmploymentType, WorkplaceType } from './job';
import type { ApplicationStatus } from './application';

export interface SkillMatchBreakdown {
  skillId: string;
  skillName: string;
  isRequired: boolean;
  candidateHasSkill: boolean;
  candidateYearsExperience: number;
  requiredYearsExperience: number;
  experienceAdequacyPercentage: number;
  contributionPercentage: number;
  isExperienceRequirementMet: boolean;
}

export interface JobMatch {
  jobPostingId: string;
  jobTitle: string;
  organizationName: string;
  departmentName: string;
  score: number;
  requiredSkillCoveragePercentage: number;
  requiredSkillsMatched: number;
  requiredSkillsTotal: number;
  preferredSkillsMatched: number;
  preferredSkillsTotal: number;
  missingRequiredSkills: string[];
  skillBreakdown: SkillMatchBreakdown[];
  summary: string;
}

export interface JobRecommendationListItem {
  jobPostingId: string;
  jobTitle: string;
  organizationName: string;
  departmentName: string;
  location: string;
  employmentType: EmploymentType;
  workplaceType: WorkplaceType;
  score: number;
  requiredSkillCoveragePercentage: number;
  missingRequiredSkills: string[];
  matchedSkillSummary: string;
  applicationDeadlineUtc: string | null;
  publishedAtUtc: string | null;
  createdAtUtc: string;
}

export interface RankedApplicationListItem {
  applicationId: string;
  candidateProfileId: string;
  candidateName: string;
  candidateHeadline: string;
  candidateLocation: string;
  candidateYearsOfExperience: number;
  status: ApplicationStatus;
  appliedAtUtc: string;
  score: number;
  requiredSkillCoveragePercentage: number;
  missingRequiredSkills: string[];
  matchedSkillSummary: string;
}

export interface RecommendationSearchFilters {
  search?: string;
  minScore?: number;
  organizationId?: string;
  departmentId?: string;
  employmentType?: EmploymentType;
  workplaceType?: WorkplaceType;
  page?: number;
  pageSize?: number;
}

export interface RankedApplicationSearchFilters {
  status?: ApplicationStatus;
  minScore?: number;
  page?: number;
  pageSize?: number;
}
