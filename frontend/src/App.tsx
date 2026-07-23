import { Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './routes/ProtectedRoute';
import { CandidateRoute } from './routes/CandidateRoute';
import { RecruiterRoute } from './routes/RecruiterRoute';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { DashboardPage } from './pages/DashboardPage';
import { CandidateProfilePage } from './pages/CandidateProfilePage';
import { RecruiterJobsPage } from './pages/RecruiterJobsPage';
import { CreateJobPage } from './pages/CreateJobPage';
import { EditJobPage } from './pages/EditJobPage';
import { JobsPage } from './pages/JobsPage';
import { JobDetailsPage } from './pages/JobDetailsPage';
import './App.css';

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route element={<ProtectedRoute />}>
        <Route path="/" element={<DashboardPage />} />
        {/* Published-job browsing — any authenticated user. */}
        <Route path="/jobs" element={<JobsPage />} />
        <Route path="/jobs/:id" element={<JobDetailsPage />} />
      </Route>
      <Route element={<CandidateRoute />}>
        <Route path="/candidate/profile" element={<CandidateProfilePage />} />
      </Route>
      <Route element={<RecruiterRoute />}>
        <Route path="/recruiter/jobs" element={<RecruiterJobsPage />} />
        <Route path="/recruiter/jobs/new" element={<CreateJobPage />} />
        <Route path="/recruiter/jobs/:id/edit" element={<EditJobPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
