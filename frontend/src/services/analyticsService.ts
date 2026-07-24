import { apiRequest } from './apiClient';
import { tokenStorage } from './tokenStorage';
import type {
  AdminAnalyticsOverview,
  AnalyticsDateRange,
  HiringFunnel,
  RecruiterAnalyticsOverview,
  RecruiterJobAnalytics,
} from '../types/analytics';

// Analytics calls. Everything is computed on demand server-side; nothing is stored.
// The recruiter/administrator identity comes from the JWT.
function authToken(): string | null {
  return tokenStorage.get();
}

function buildRangeQuery(range: AnalyticsDateRange = {}): string {
  const params = new URLSearchParams();
  if (range.fromUtc) params.set('fromUtc', range.fromUtc);
  if (range.toUtc) params.set('toUtc', range.toUtc);
  const query = params.toString();
  return query ? `?${query}` : '';
}

export const analyticsService = {
  // --- Administrator ---
  getAdminOverview(range: AnalyticsDateRange = {}): Promise<AdminAnalyticsOverview> {
    return apiRequest<AdminAnalyticsOverview>(
      `/api/admin/analytics/overview${buildRangeQuery(range)}`,
      { token: authToken() },
    );
  },

  getHiringFunnel(range: AnalyticsDateRange = {}): Promise<HiringFunnel> {
    return apiRequest<HiringFunnel>(
      `/api/admin/analytics/hiring-funnel${buildRangeQuery(range)}`,
      { token: authToken() },
    );
  },

  // --- Recruiter (own jobs only) ---
  getRecruiterOverview(range: AnalyticsDateRange = {}): Promise<RecruiterAnalyticsOverview> {
    return apiRequest<RecruiterAnalyticsOverview>(
      `/api/recruiter/analytics/overview${buildRangeQuery(range)}`,
      { token: authToken() },
    );
  },

  getRecruiterJobAnalytics(
    jobId: string,
    range: AnalyticsDateRange = {},
  ): Promise<RecruiterJobAnalytics> {
    return apiRequest<RecruiterJobAnalytics>(
      `/api/recruiter/analytics/jobs/${jobId}${buildRangeQuery(range)}`,
      { token: authToken() },
    );
  },
};
