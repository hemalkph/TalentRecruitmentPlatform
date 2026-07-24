import { Link } from 'react-router-dom';
import { ArrowRight, BarChart3, Briefcase, CalendarDays, FileText, ScrollText, Users } from 'lucide-react';
import { analyticsService } from '@/services/analyticsService';
import { auditService } from '@/services/auditService';
import type { StatusCount } from '@/types/analytics';
import { ROLE_LABELS } from '@/types/administration';
import { auditActionLabel } from '@/types/audit';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from '@/components/dashboard/DashboardMetricCard';
import { DashboardSection } from '@/components/dashboard/DashboardSection';
import { DashboardQuickActions } from '@/components/dashboard/DashboardQuickActions';
import { StatusBreakdownList } from '@/components/dashboard/StatusBreakdownList';
import { StatusBadge } from '@/components/dashboard/StatusBadge';
import {
  DashboardEmptyState,
  DashboardErrorState,
  DashboardListSkeleton,
  DashboardMetricsSkeleton,
} from '@/components/dashboard/DashboardStates';
import { useAsyncData } from '@/components/dashboard/useAsyncData';
import { Button } from '@/components/ui/button';
import { formatDateTime } from '@/lib/format';

export function AdminDashboard() {
  const overview = useAsyncData(() => analyticsService.getAdminOverview());
  const funnel = useAsyncData(() => analyticsService.getHiringFunnel());
  const audit = useAsyncData(() => auditService.searchAuditLogs({ page: 1, pageSize: 6 }));

  const userStatusCounts: StatusCount[] = overview.data
    ? [
        { status: 'Active', count: overview.data.activeUsers },
        { status: 'Deactivated', count: overview.data.inactiveUsers },
      ]
    : [];

  const funnelCounts: StatusCount[] = funnel.data
    ? [
        { status: 'Submitted', count: funnel.data.submitted },
        { status: 'Under review', count: funnel.data.underReview },
        { status: 'Shortlisted', count: funnel.data.shortlisted },
        { status: 'Interview scheduled', count: funnel.data.interviewScheduled },
        { status: 'Selected', count: funnel.data.selected },
        { status: 'Rejected', count: funnel.data.rejected },
        { status: 'Withdrawn', count: funnel.data.withdrawn },
      ]
    : [];

  return (
    <main className="flex flex-1 flex-col gap-6 p-4 sm:p-6">
      <DashboardPageHeader
        title="Platform overview"
        description="Users, activity and recruitment health across the platform."
        actions={
          <DashboardQuickActions
            actions={[
              { label: 'Manage users', to: '/admin/users', icon: Users, primary: true },
              { label: 'Analytics', to: '/admin/analytics', icon: BarChart3 },
              { label: 'Audit logs', to: '/admin/audit-logs', icon: ScrollText },
            ]}
          />
        }
      />

      {overview.loading ? (
        <DashboardMetricsSkeleton />
      ) : overview.error ? (
        <DashboardErrorState message={overview.error} />
      ) : overview.data ? (
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
          <DashboardMetricCard
            label="Total users"
            value={overview.data.totalUsers}
            icon={Users}
            hint={`${overview.data.activeUsers} active · ${overview.data.inactiveUsers} deactivated`}
          />
          <DashboardMetricCard
            label="Jobs"
            value={overview.data.totalJobs}
            icon={Briefcase}
            hint={`${overview.data.organizations} orgs · ${overview.data.departments} depts`}
          />
          <DashboardMetricCard
            label="Applications"
            value={overview.data.totalApplications}
            icon={FileText}
            hint={`${overview.data.selectedApplications} selected`}
          />
          <DashboardMetricCard
            label="Interviews"
            value={overview.data.totalInterviews}
            icon={CalendarDays}
            hint={`${overview.data.evaluationsSubmitted} evaluations`}
          />
        </div>
      ) : null}

      <div className="grid gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-4 lg:col-span-2">
          <DashboardSection
            title="Platform hiring funnel"
            description="Applications by current stage across the platform."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/admin/analytics">
                  Full analytics <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {funnel.loading ? (
              <DashboardListSkeleton />
            ) : funnel.error ? (
              <DashboardErrorState message={funnel.error} />
            ) : (
              <StatusBreakdownList counts={funnelCounts} emptyLabel="No application activity yet." />
            )}
          </DashboardSection>

          <DashboardSection
            title="Recent administrative activity"
            description="The latest recorded, append-only audit events."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/admin/audit-logs">
                  View all <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {audit.loading ? (
              <DashboardListSkeleton />
            ) : audit.error ? (
              <DashboardErrorState message={audit.error} />
            ) : (audit.data?.items.length ?? 0) === 0 ? (
              <DashboardEmptyState
                icon={ScrollText}
                title="No activity recorded yet"
                description="Administrative actions will be listed here as they happen."
              />
            ) : (
              <ul className="divide-y">
                {audit.data?.items.map((event) => (
                  <li key={event.id} className="flex items-start justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <div className="flex flex-wrap items-center gap-2">
                        <StatusBadge tone="neutral" label={auditActionLabel(event.action)} />
                        <span className="text-xs text-muted-foreground">{event.entityType}</span>
                      </div>
                      <p className="mt-1 truncate text-sm text-foreground">{event.description}</p>
                      <p className="truncate text-xs text-muted-foreground">
                        {event.actorName} · {formatDateTime(event.createdAtUtc)}
                      </p>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>
        </div>

        <div className="flex flex-col gap-4">
          <DashboardSection title="User status" description="Active versus deactivated accounts.">
            {overview.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : (
              <StatusBreakdownList counts={userStatusCounts} emptyLabel="No users yet." />
            )}
          </DashboardSection>

          <DashboardSection title="Role distribution" description="How accounts are spread across roles.">
            {overview.loading ? (
              <DashboardListSkeleton rows={3} />
            ) : (
              <StatusBreakdownList
                counts={overview.data?.usersByRole ?? []}
                labelMap={ROLE_LABELS}
                emptyLabel="No role data yet."
              />
            )}
          </DashboardSection>
        </div>
      </div>
    </main>
  );
}
