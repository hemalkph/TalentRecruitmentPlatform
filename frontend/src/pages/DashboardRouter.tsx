import { useAuth } from '@/contexts/useAuth';
import { primaryRole } from '@/components/layout/RoleNavigation';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardEmptyState } from '@/components/dashboard/DashboardStates';
import { CandidateDashboard } from './dashboards/CandidateDashboard';
import { RecruiterDashboard } from './dashboards/RecruiterDashboard';
import { HiringManagerDashboard } from './dashboards/HiringManagerDashboard';
import { AdminDashboard } from './dashboards/AdminDashboard';

/**
 * Renders the dashboard for the authenticated user's primary role. The portal
 * shell is provided by the parent layout route, so each dashboard only supplies
 * its own `<main>` content.
 */
export function DashboardRouter() {
  const { user } = useAuth();
  const role = primaryRole(user?.roles ?? []);

  switch (role) {
    case 'Candidate':
      return <CandidateDashboard />;
    case 'Recruiter':
      return <RecruiterDashboard />;
    case 'HiringManager':
      return <HiringManagerDashboard />;
    case 'Administrator':
      return <AdminDashboard />;
    default:
      return (
        <main className="flex flex-1 flex-col gap-6 p-4 sm:p-6">
          <DashboardPageHeader title="Dashboard" description={user?.fullName} />
          <DashboardEmptyState
            title="No dashboard for this account"
            description="Your account doesn't have a recognised role yet."
          />
        </main>
      );
  }
}
