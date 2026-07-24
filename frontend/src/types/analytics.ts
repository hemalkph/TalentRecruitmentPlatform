// Analytics types, mirroring the backend DTOs (camelCase JSON). All by-status
// collections are current-status counts in a fixed, deterministic order — never a
// historical time-series. Nothing here is persisted server-side.

export interface StatusCount {
  status: string;
  count: number;
}

export interface AdminAnalyticsOverview {
  totalUsers: number;
  activeUsers: number;
  inactiveUsers: number;
  usersByRole: StatusCount[];

  organizations: number;
  departments: number;

  totalJobs: number;
  jobsByStatus: StatusCount[];

  totalApplications: number;
  applicationsByStatus: StatusCount[];
  selectedApplications: number;
  rejectedApplications: number;

  totalInterviews: number;
  interviewsByStatus: StatusCount[];
  evaluationsSubmitted: number;

  recentAuditActivityCount: number;
}

export interface HiringFunnel {
  submitted: number;
  underReview: number;
  shortlisted: number;
  interviewScheduled: number;
  selected: number;
  rejected: number;
  withdrawn: number;
  basis: string;
}

export interface TopJobAnalyticsItem {
  jobPostingId: string;
  jobTitle: string;
  applicationCount: number;
}

export interface RecruiterAnalyticsOverview {
  totalJobs: number;
  publishedJobs: number;
  draftJobs: number;
  closedJobs: number;
  jobsByStatus: StatusCount[];

  totalApplications: number;
  applicationsByStatus: StatusCount[];
  selectedCandidates: number;

  scheduledInterviews: number;
  completedInterviews: number;
  cancelledInterviews: number;
  evaluationsSubmitted: number;

  topJobsByApplications: TopJobAnalyticsItem[];
}

export interface RecruiterJobAnalytics {
  jobPostingId: string;
  jobTitle: string;
  totalApplications: number;
  applicationsByStatus: StatusCount[];
  scheduledInterviews: number;
  completedInterviews: number;
  cancelledInterviews: number;
  evaluationsSubmitted: number;
  selectedCandidates: number;
}

export interface AnalyticsDateRange {
  fromUtc?: string;
  toUtc?: string;
}
