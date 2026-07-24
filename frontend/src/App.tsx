import { Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './routes/ProtectedRoute';
import { CandidateRoute } from './routes/CandidateRoute';
import { RecruiterRoute } from './routes/RecruiterRoute';
import { HiringManagerRoute } from './routes/HiringManagerRoute';
import { AdminRoute } from './routes/AdminRoute';
import { LandingPage } from './pages/LandingPage';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { DashboardPage } from './pages/DashboardPage';
import { CandidateProfilePage } from './pages/CandidateProfilePage';
import { RecruiterJobsPage } from './pages/RecruiterJobsPage';
import { CreateJobPage } from './pages/CreateJobPage';
import { EditJobPage } from './pages/EditJobPage';
import { JobsPage } from './pages/JobsPage';
import { JobDetailsPage } from './pages/JobDetailsPage';
import { ApplyToJobPage } from './pages/ApplyToJobPage';
import { CandidateApplicationsPage } from './pages/CandidateApplicationsPage';
import { CandidateApplicationDetailsPage } from './pages/CandidateApplicationDetailsPage';
import { RecruiterJobApplicationsPage } from './pages/RecruiterJobApplicationsPage';
import { RecruiterApplicationDetailsPage } from './pages/RecruiterApplicationDetailsPage';
import { CandidateRecommendationsPage } from './pages/CandidateRecommendationsPage';
import { JobMatchPage } from './pages/JobMatchPage';
import { RecruiterRankedApplicationsPage } from './pages/RecruiterRankedApplicationsPage';
import { CandidateInterviewsPage } from './pages/CandidateInterviewsPage';
import { CandidateInterviewDetailsPage } from './pages/CandidateInterviewDetailsPage';
import { RecruiterApplicationInterviewsPage } from './pages/RecruiterApplicationInterviewsPage';
import { ScheduleInterviewPage } from './pages/ScheduleInterviewPage';
import { RecruiterInterviewDetailsPage } from './pages/RecruiterInterviewDetailsPage';
import { EditInterviewPage } from './pages/EditInterviewPage';
import { HiringManagerInterviewsPage } from './pages/HiringManagerInterviewsPage';
import { HiringManagerInterviewDetailsPage } from './pages/HiringManagerInterviewDetailsPage';
import { SubmitInterviewEvaluationPage } from './pages/SubmitInterviewEvaluationPage';
import { RecruiterAnalyticsPage } from './pages/RecruiterAnalyticsPage';
import { RecruiterJobAnalyticsPage } from './pages/RecruiterJobAnalyticsPage';
import { AdminUsersPage } from './pages/AdminUsersPage';
import { AdminUserDetailsPage } from './pages/AdminUserDetailsPage';
import { AdminAnalyticsPage } from './pages/AdminAnalyticsPage';
import { AdminAuditLogsPage } from './pages/AdminAuditLogsPage';
import { AppShell } from './components/layout/AppShell';
import './App.css';

function App() {
  return (
    <Routes>
      {/* Public landing page — the application's entry route. */}
      <Route path="/" element={<LandingPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route element={<ProtectedRoute />}>
        {/* Shared authenticated shell (sidebar + header) wraps every signed-in page. */}
        <Route element={<AppShell />}>
          {/* Role-aware dashboard — any authenticated user. */}
          <Route path="/dashboard" element={<DashboardPage />} />
          {/* Published-job browsing — any authenticated user. */}
          <Route path="/jobs" element={<JobsPage />} />
          <Route path="/jobs/:id" element={<JobDetailsPage />} />
          <Route element={<CandidateRoute />}>
            <Route path="/candidate/profile" element={<CandidateProfilePage />} />
            {/* Applying and application tracking — Candidate role. */}
            <Route path="/jobs/:jobId/apply" element={<ApplyToJobPage />} />
            <Route path="/candidate/applications" element={<CandidateApplicationsPage />} />
            <Route path="/candidate/applications/:applicationId" element={<CandidateApplicationDetailsPage />} />
            {/* Matching & recommendations — Candidate role. */}
            <Route path="/candidate/recommendations" element={<CandidateRecommendationsPage />} />
            <Route path="/jobs/:jobId/match" element={<JobMatchPage />} />
            {/* Interviews — Candidate role (own interviews only, no evaluation content). */}
            <Route path="/candidate/interviews" element={<CandidateInterviewsPage />} />
            <Route path="/candidate/interviews/:interviewId" element={<CandidateInterviewDetailsPage />} />
          </Route>
          <Route element={<RecruiterRoute />}>
            <Route path="/recruiter/jobs" element={<RecruiterJobsPage />} />
            <Route path="/recruiter/jobs/new" element={<CreateJobPage />} />
            <Route path="/recruiter/jobs/:id/edit" element={<EditJobPage />} />
            {/* Applicant management — Recruiter role. */}
            <Route path="/recruiter/jobs/:jobId/applications" element={<RecruiterJobApplicationsPage />} />
            <Route path="/recruiter/applications/:applicationId" element={<RecruiterApplicationDetailsPage />} />
            {/* Applicant ranking — Recruiter role. */}
            <Route path="/recruiter/jobs/:jobId/ranked-applications" element={<RecruiterRankedApplicationsPage />} />
            {/* Interview management — Recruiter role. */}
            <Route path="/recruiter/applications/:applicationId/interviews" element={<RecruiterApplicationInterviewsPage />} />
            <Route path="/recruiter/applications/:applicationId/interviews/new" element={<ScheduleInterviewPage />} />
            <Route path="/recruiter/interviews/:interviewId" element={<RecruiterInterviewDetailsPage />} />
            <Route path="/recruiter/interviews/:interviewId/edit" element={<EditInterviewPage />} />
            {/* Recruiter-owned analytics — Recruiter role. */}
            <Route path="/recruiter/analytics" element={<RecruiterAnalyticsPage />} />
            <Route path="/recruiter/analytics/jobs/:jobId" element={<RecruiterJobAnalyticsPage />} />
          </Route>
          <Route element={<HiringManagerRoute />}>
            {/* Assigned interviews & evaluation — HiringManager role. */}
            <Route path="/hiring-manager/interviews" element={<HiringManagerInterviewsPage />} />
            <Route path="/hiring-manager/interviews/:interviewId" element={<HiringManagerInterviewDetailsPage />} />
            <Route path="/hiring-manager/interviews/:interviewId/evaluate" element={<SubmitInterviewEvaluationPage />} />
          </Route>
          <Route element={<AdminRoute />}>
            {/* Administration, analytics & audit — Administrator role. */}
            <Route path="/admin/users" element={<AdminUsersPage />} />
            <Route path="/admin/users/:userId" element={<AdminUserDetailsPage />} />
            <Route path="/admin/analytics" element={<AdminAnalyticsPage />} />
            <Route path="/admin/audit-logs" element={<AdminAuditLogsPage />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
