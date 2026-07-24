import { useCallback } from 'react';
import { Link } from 'react-router-dom';
import { Bar, BarChart, CartesianGrid, XAxis, YAxis } from 'recharts';
import {
  Activity,
  ArrowRight,
  BarChart3,
  Briefcase,
  Building2,
  CalendarClock,
  FileText,
  ScrollText,
  ShieldCheck,
  UserCheck,
  Users,
  UserX,
} from 'lucide-react';
import { analyticsService } from '@/services/analyticsService';
import { auditService } from '@/services/auditService';
import type { AdminAnalyticsOverview, HiringFunnel } from '@/types/analytics';
import type { AuditLog } from '@/types/audit';
import { auditActionLabel } from '@/types/audit';
import { roleLabel } from '@/types/administration';
import { formatDateTime } from '@/utils/jobFormat';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from './DashboardMetricCard';
import { DashboardSection } from './DashboardSection';
import { DashboardEmptyState } from './DashboardEmptyState';
import { DashboardErrorState } from './DashboardErrorState';
import { DashboardSkeleton } from './DashboardSkeleton';
import { DashboardQuickActions } from './DashboardQuickActions';
import { ResponsiveDataTable } from './ResponsiveDataTable';
import type { DataColumn } from './ResponsiveDataTable';
import { useDashboardData } from './useDashboardData';
import { Progress } from '@/components/ui/progress';
import { Button } from '@/components/ui/button';
import { ChartContainer, ChartTooltip, ChartTooltipContent } from '@/components/ui/chart';
import type { ChartConfig } from '@/components/ui/chart';

interface AdministratorDashboardData {
  overview: AdminAnalyticsOverview;
  funnel: HiringFunnel | null;
  audit: AuditLog[];
}

const FUNNEL_ROWS: { key: keyof HiringFunnel; label: string }[] = [
  { key: 'submitted', label: 'Submitted' },
  { key: 'underReview', label: 'Under review' },
  { key: 'shortlisted', label: 'Shortlisted' },
  { key: 'interviewScheduled', label: 'Interview scheduled' },
  { key: 'selected', label: 'Selected' },
];

const roleChartConfig: ChartConfig = {
  count: { label: 'Users', color: 'var(--chart-1)' },
};

const auditColumns: DataColumn<AuditLog>[] = [
  {
    key: 'action',
    header: 'Action',
    primary: true,
    cell: (log) => <span className="font-medium text-foreground">{auditActionLabel(log.action)}</span>,
  },
  { key: 'actor', header: 'Actor', cell: (log) => log.actorName || 'System' },
  { key: 'entity', header: 'Entity', cell: (log) => log.entityType },
  {
    key: 'when',
    header: 'When',
    className: 'tabular-nums',
    cell: (log) => formatDateTime(log.createdAtUtc),
  },
];

export function AdministratorDashboard() {
  const loader = useCallback(async (): Promise<AdministratorDashboardData> => {
    const [overviewR, funnelR, auditR] = await Promise.allSettled([
      analyticsService.getAdminOverview(),
      analyticsService.getHiringFunnel(),
      auditService.searchAuditLogs({ page: 1, pageSize: 8 }),
    ]);

    if (overviewR.status === 'rejected') throw overviewR.reason;

    return {
      overview: overviewR.value,
      funnel: funnelR.status === 'fulfilled' ? funnelR.value : null,
      audit: auditR.status === 'fulfilled' ? auditR.value.items : [],
    };
  }, []);

  const { data, loading, error, reload } = useDashboardData(loader);

  if (loading) {
    return (
      <main className="flex flex-1 flex-col gap-6">
        <DashboardSkeleton />
      </main>
    );
  }

  if (error || !data) {
    return (
      <main className="flex flex-1 flex-col gap-6">
        <DashboardPageHeader title="Platform overview" />
        <DashboardErrorState message={error ?? 'No data available.'} onRetry={reload} />
      </main>
    );
  }

  const { overview, funnel, audit } = data;
  const roleData = overview.usersByRole.map((entry) => ({
    role: roleLabel(entry.status),
    count: entry.count,
  }));
  const funnelMax = funnel
    ? Math.max(1, ...FUNNEL_ROWS.map((row) => funnel[row.key] as number))
    : 1;

  const quickActions = [
    { title: 'Manage users', description: 'Roles and account status', to: '/admin/users', icon: Users },
    { title: 'Platform analytics', description: 'Full metrics and funnel', to: '/admin/analytics', icon: BarChart3 },
    { title: 'Audit logs', description: 'Administrative activity trail', to: '/admin/audit-logs', icon: ScrollText },
  ];

  return (
    <main className="flex flex-1 flex-col gap-6">
      <DashboardPageHeader
        eyebrow="Administrator"
        title="Platform overview"
        description="Users, hiring activity and recent administrative events across the whole platform."
        actions={
          <>
            <Button asChild variant="outline">
              <Link to="/admin/analytics">
                <BarChart3 />
                Analytics
              </Link>
            </Button>
            <Button asChild>
              <Link to="/admin/users">
                <Users />
                Manage users
              </Link>
            </Button>
          </>
        }
      />

      <section aria-label="Key figures" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <DashboardMetricCard
          label="Total users"
          value={overview.totalUsers}
          icon={Users}
          tone="primary"
          hint={`${overview.activeUsers} active · ${overview.inactiveUsers} inactive`}
        />
        <DashboardMetricCard
          label="Active users"
          value={overview.activeUsers}
          icon={UserCheck}
          tone="success"
        />
        <DashboardMetricCard
          label="Total jobs"
          value={overview.totalJobs}
          icon={Briefcase}
          tone="info"
          hint={`${overview.organizations} orgs · ${overview.departments} departments`}
        />
        <DashboardMetricCard
          label="Applications"
          value={overview.totalApplications}
          icon={FileText}
          tone="purple"
          hint={`${overview.selectedApplications} selected · ${overview.rejectedApplications} rejected`}
        />
      </section>

      <div className="grid gap-6 lg:grid-cols-2">
        <DashboardSection
          title="Users by role"
          description="How platform accounts are distributed across roles."
        >
          {roleData.length === 0 ? (
            <DashboardEmptyState icon={Users} title="No users to show" />
          ) : (
            <figure className="space-y-3">
              <ChartContainer config={roleChartConfig} className="h-[200px] w-full">
                <BarChart accessibilityLayer data={roleData} layout="vertical" margin={{ left: 8, right: 16 }}>
                  <CartesianGrid horizontal={false} />
                  <XAxis type="number" dataKey="count" hide />
                  <YAxis
                    type="category"
                    dataKey="role"
                    tickLine={false}
                    axisLine={false}
                    width={104}
                    className="text-xs"
                  />
                  <ChartTooltip cursor={false} content={<ChartTooltipContent />} />
                  <Bar dataKey="count" fill="var(--color-count)" radius={[0, 4, 4, 0]} />
                </BarChart>
              </ChartContainer>
              <figcaption className="sr-only">
                Users per role:{' '}
                {roleData.map((entry) => `${entry.role}, ${entry.count}`).join('; ')}.
              </figcaption>
              <ul className="flex flex-wrap gap-x-6 gap-y-1 text-sm">
                {roleData.map((entry) => (
                  <li key={entry.role} className="text-muted-foreground">
                    <span className="font-semibold tabular-nums text-foreground">{entry.count}</span>{' '}
                    {entry.role}
                  </li>
                ))}
              </ul>
            </figure>
          )}
        </DashboardSection>

        <DashboardSection
          title="Platform hiring funnel"
          description={funnel ? funnel.basis : 'Applicants at each stage across the platform.'}
        >
          {!funnel || funnel.submitted === 0 ? (
            <DashboardEmptyState
              icon={Activity}
              title="No applications yet"
              description="The platform funnel will populate as candidates apply and progress."
            />
          ) : (
            <ul className="flex flex-col gap-3">
              {FUNNEL_ROWS.map((row) => {
                const value = funnel[row.key] as number;
                return (
                  <li key={row.key} className="grid grid-cols-[9rem_1fr_2.5rem] items-center gap-3">
                    <span className="text-sm text-foreground">{row.label}</span>
                    <Progress
                      value={(value / funnelMax) * 100}
                      className="h-2.5"
                      aria-label={`${row.label}: ${value}`}
                    />
                    <span className="text-right text-sm font-semibold tabular-nums text-foreground">
                      {value}
                    </span>
                  </li>
                );
              })}
            </ul>
          )}
        </DashboardSection>
      </div>

      <DashboardSection
        title="Recent administrative activity"
        description="The latest entries in the append-only audit log."
        action={
          <Button asChild variant="ghost" size="sm">
            <Link to="/admin/audit-logs">
              View audit logs
              <ArrowRight />
            </Link>
          </Button>
        }
        flush
      >
        {audit.length === 0 ? (
          <div className="px-6">
            <DashboardEmptyState
              icon={ScrollText}
              title="No audit events yet"
              description="Administrative actions such as role changes and job updates will be recorded here."
            />
          </div>
        ) : (
          <div className="px-6">
            <ResponsiveDataTable
              caption="Recent audit log entries"
              columns={auditColumns}
              rows={audit}
              getRowKey={(log) => log.id}
            />
          </div>
        )}
      </DashboardSection>

      <DashboardSection title="Platform content" description="Totals across the recruitment workflow.">
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <DashboardMetricCard label="Organizations" value={overview.organizations} icon={Building2} tone="info" />
          <DashboardMetricCard label="Inactive users" value={overview.inactiveUsers} icon={UserX} tone={overview.inactiveUsers > 0 ? 'warning' : 'neutral'} />
          <DashboardMetricCard label="Interviews" value={overview.totalInterviews} icon={CalendarClock} tone="teal" />
          <DashboardMetricCard label="Evaluations" value={overview.evaluationsSubmitted} icon={ShieldCheck} tone="success" />
        </div>
      </DashboardSection>

      <DashboardSection title="Quick actions" description="Administrative shortcuts.">
        <DashboardQuickActions actions={quickActions} />
      </DashboardSection>
    </main>
  );
}
