// Candidate profile & skill types, mirroring the backend DTOs.
// Enums are sent/received as readable strings (e.g. "Intermediate").

export type EducationLevel =
  | 'Secondary'
  | 'Diploma'
  | 'Bachelors'
  | 'Masters'
  | 'Doctorate'
  | 'Other';

export type SkillProficiencyLevel = 'Beginner' | 'Intermediate' | 'Advanced' | 'Expert';

export const EDUCATION_LEVELS: EducationLevel[] = [
  'Secondary',
  'Diploma',
  'Bachelors',
  'Masters',
  'Doctorate',
  'Other',
];

export const PROFICIENCY_LEVELS: SkillProficiencyLevel[] = [
  'Beginner',
  'Intermediate',
  'Advanced',
  'Expert',
];

export interface CandidateSkillResponse {
  skillId: string;
  skillName: string;
  proficiencyLevel: SkillProficiencyLevel;
  yearsOfExperience: number;
}

export interface CandidateProfileResponse {
  id: string;
  headline: string;
  professionalSummary: string;
  phoneNumber: string;
  location: string;
  yearsOfExperience: number;
  educationLevel: EducationLevel;
  createdAtUtc: string;
  updatedAtUtc: string;
  skills: CandidateSkillResponse[];
}

export interface UpsertCandidateProfileRequest {
  headline: string;
  professionalSummary: string;
  phoneNumber: string;
  location: string;
  yearsOfExperience: number;
  educationLevel: EducationLevel;
}

export interface AddCandidateSkillRequest {
  skillName: string;
  proficiencyLevel: SkillProficiencyLevel;
  yearsOfExperience: number;
}

export interface UpdateCandidateSkillRequest {
  proficiencyLevel: SkillProficiencyLevel;
  yearsOfExperience: number;
}

export interface SkillSearchResponse {
  id: string;
  name: string;
}
