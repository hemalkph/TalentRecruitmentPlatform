// Interview & evaluation types, mirroring the backend DTOs (camelCase JSON).
// Enums are sent/received as readable strings matching the backend enums exactly.

export type InterviewMode = 'Online' | 'InPerson' | 'Phone';

export const INTERVIEW_MODES: InterviewMode[] = ['Online', 'InPerson', 'Phone'];

export const INTERVIEW_MODE_LABELS: Record<InterviewMode, string> = {
  Online: 'Online',
  InPerson: 'In person',
  Phone: 'Phone',
};

export type InterviewStatus = 'Scheduled' | 'Completed' | 'Cancelled';

export const INTERVIEW_STATUS_LABELS: Record<InterviewStatus, string> = {
  Scheduled: 'Scheduled',
  Completed: 'Completed',
  Cancelled: 'Cancelled',
};

export type EvaluationRecommendation =
  | 'StrongHire'
  | 'Hire'
  | 'Neutral'
  | 'NoHire'
  | 'StrongNoHire';

export const EVALUATION_RECOMMENDATIONS: EvaluationRecommendation[] = [
  'StrongHire',
  'Hire',
  'Neutral',
  'NoHire',
  'StrongNoHire',
];

export const EVALUATION_RECOMMENDATION_LABELS: Record<EvaluationRecommendation, string> = {
  StrongHire: 'Strong hire',
  Hire: 'Hire',
  Neutral: 'Neutral',
  NoHire: 'No hire',
  StrongNoHire: 'Strong no hire',
};

// --- Hiring manager lookup (recruiter) ---
export interface HiringManagerSummary {
  userId: string;
  fullName: string;
  email: string;
}

// --- Evaluation (recruiter + hiring manager, never candidate) ---
export interface InterviewEvaluation {
  id: string;
  interviewId: string;
  evaluatorName: string;
  technicalScore: number;
  communicationScore: number;
  problemSolvingScore: number;
  cultureFitScore: number;
  averageScore: number;
  recommendation: EvaluationRecommendation;
  strengths: string | null;
  concerns: string | null;
  comments: string | null;
  submittedAtUtc: string;
}

// --- Recruiter interview views ---
export interface RecruiterInterviewListItem {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  candidateName: string;
  hiringManagerName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  status: InterviewStatus;
  hasEvaluation: boolean;
}

export interface RecruiterInterviewDetails {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  candidateName: string;
  hiringManagerUserId: string;
  hiringManagerName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  notes: string | null;
  status: InterviewStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  completedAtUtc: string | null;
  cancelledAtUtc: string | null;
  evaluation: InterviewEvaluation | null;
}

// --- Candidate interview views (no evaluation, no internal notes/ids) ---
export interface CandidateInterviewListItem {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  status: InterviewStatus;
}

export interface CandidateInterviewDetails {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  status: InterviewStatus;
}

// --- Hiring manager interview views ---
export interface HiringManagerInterviewListItem {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  candidateName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  status: InterviewStatus;
  hasEvaluation: boolean;
}

export interface HiringManagerInterviewDetails {
  id: string;
  jobApplicationId: string;
  jobTitle: string;
  organizationName: string;
  candidateName: string;
  roundNumber: number;
  title: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  notes: string | null;
  status: InterviewStatus;
  evaluation: InterviewEvaluation | null;
}

// --- Requests ---
export interface CreateInterviewRequest {
  roundNumber: number;
  title: string;
  interviewerUserId: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  notes: string | null;
}

export interface UpdateInterviewRequest {
  title: string;
  interviewerUserId: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  notes: string | null;
}

export interface SubmitInterviewEvaluationRequest {
  technicalScore: number;
  communicationScore: number;
  problemSolvingScore: number;
  cultureFitScore: number;
  recommendation: EvaluationRecommendation;
  strengths: string | null;
  concerns: string | null;
  comments: string | null;
}

export interface InterviewSearchFilters {
  status?: InterviewStatus;
  page?: number;
  pageSize?: number;
}
