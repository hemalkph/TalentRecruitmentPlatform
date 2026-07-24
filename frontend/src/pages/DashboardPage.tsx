import { Link } from 'react-router-dom';
import { Briefcase } from 'lucide-react';
import { useAuth } from '@/contexts/useAuth';
import { getPrimaryRole } from '@/components/layout/RoleNavigation';
import { CandidateDashboard } from '@/components/dashboard/CandidateDashboard';
import { RecruiterDashboard } from '@/components/dashboard/RecruiterDashboard';
import { HiringManagerDashboard } from '@/components/dashboard/HiringManagerDashboard';
import { AdministratorDashboard } from '@/components/dashboard/AdministratorDashboard';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardEmptyState } from '@/components/dashboard/DashboardEmptyState';
import { Button } from '@/components/ui/button';

/**
 * Role-aware dashboard entry. Renders the dashboard for the user's primary
 * (most-privileged) role. A single account with several roles reaches the other
 * areas through the sidebar, which lists every role's destinations.
 */
export function DashboardPage() {
  const { user } = useAuth();
  const primaryRole = getPrimaryRole(user?.roles ?? []);

  switch (primaryRole) {
    case 'Administrator':
      return <AdministratorDashboard />;
    case 'Recruiter':
      return <RecruiterDashboard />;
    case 'HiringManager':
      return <HiringManagerDashboard />;
    case 'Candidate':
      return <CandidateDashboard />;
    default:
      return (
        <main className="flex flex-1 flex-col gap-6">
          <DashboardPageHeader
            title="Welcome"
            description="Your account doesn't have a workspace role assigned yet."
          />
          <DashboardEmptyState
            icon={Briefcase}
            title="No workspace assigned"
            description="An administrator can assign your role. In the meantime you can browse published jobs."
            action={
              <Button asChild>
                <Link to="/jobs">Browse jobs</Link>
              </Button>
            }
          />
        </main>
      );
  }
}
