import { Link } from 'react-router-dom';
import { ArrowRight, CalendarDays, ClipboardCheck, ClipboardList, CircleCheck } from 'lucide-react';
import { interviewService } from '@/services/interviewService';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from '@/components/dashboard/DashboardMetricCard';
import { DashboardSection } from '@/components/dashboard/DashboardSection';
import { DashboardQuickActions } from '@/components/dashboard/DashboardQuickActions';
import { InterviewStatusBadge, StatusBadge } from '@/components/dashboard/StatusBadge';
import {
  DashboardEmptyState,
  DashboardErrorState,
  DashboardListSkeleton,
  DashboardMetricsSkeleton,
} from '@/components/dashboard/DashboardStates';
import { useAsyncData } from '@/components/dashboard/useAsyncData';
import { Button } from '@/components/ui/button';
import { formatDateTime } from '@/lib/format';

export function HiringManagerDashboard() {
  const interviews = useAsyncData(() => interviewService.getAssignedInterviews({ page: 1, pageSize: 50 }));

  const items = interviews.data?.items ?? [];
  const now = Date.now();
  const upcoming = items
    .filter((i) => i.status === 'Scheduled' && new Date(i.scheduledStartUtc).getTime() >= now)
    .sort((a, b) => new Date(a.scheduledStartUtc).getTime() - new Date(b.scheduledStartUtc).getTime());
  const pendingEvaluations = items.filter((i) => i.status === 'Completed' && !i.hasEvaluation);
  const completedEvaluations = items
    .filter((i) => i.hasEvaluation)
    .sort((a, b) => new Date(b.scheduledStartUtc).getTime() - new Date(a.scheduledStartUtc).getTime());

  return (
    <main className="flex flex-1 flex-col gap-6 p-4 sm:p-6">
      <DashboardPageHeader
        title="Interview overview"
        description="Interviews assigned to you and the evaluations awaiting your input."
        actions={
          <DashboardQuickActions
            actions={[
              { label: 'Assigned interviews', to: '/hiring-manager/interviews', icon: CalendarDays, primary: true },
            ]}
          />
        }
      />

      {interviews.loading ? (
        <DashboardMetricsSkeleton />
      ) : interviews.error ? (
        <DashboardErrorState message={interviews.error} />
      ) : (
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
          <DashboardMetricCard
            label="Assigned interviews"
            value={interviews.data?.totalCount ?? 0}
            icon={CalendarDays}
            hint="Total assigned to you"
          />
          <DashboardMetricCard label="Upcoming" value={upcoming.length} icon={ClipboardList} hint="Scheduled ahead" />
          <DashboardMetricCard
            label="Pending evaluations"
            value={pendingEvaluations.length}
            icon={ClipboardCheck}
            hint="Awaiting your input"
          />
          <DashboardMetricCard
            label="Completed evaluations"
            value={completedEvaluations.length}
            icon={CircleCheck}
            hint="Submitted by you"
          />
        </div>
      )}

      <div className="grid gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-4 lg:col-span-2">
          <DashboardSection
            title="Evaluations requiring attention"
            description="Completed interviews still waiting for your evaluation."
          >
            {interviews.loading ? (
              <DashboardListSkeleton />
            ) : interviews.error ? (
              <DashboardErrorState message={interviews.error} />
            ) : pendingEvaluations.length === 0 ? (
              <DashboardEmptyState
                icon={ClipboardCheck}
                title="You're all caught up"
                description="There are no evaluations waiting for your input."
              />
            ) : (
              <ul className="divide-y">
                {pendingEvaluations.map((interview) => (
                  <li key={interview.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-foreground">
                        {interview.candidateName} · {interview.jobTitle}
                      </p>
                      <p className="truncate text-xs text-muted-foreground">
                        {interview.title} · {formatDateTime(interview.scheduledStartUtc)}
                      </p>
                    </div>
                    <Button asChild size="sm">
                      <Link to={`/hiring-manager/interviews/${interview.id}/evaluate`}>Evaluate</Link>
                    </Button>
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>

          <DashboardSection
            title="Upcoming interview schedule"
            description="Interviews you are assigned to conduct."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/hiring-manager/interviews">
                  View all <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {interviews.loading ? (
              <DashboardListSkeleton />
            ) : upcoming.length === 0 ? (
              <DashboardEmptyState
                icon={CalendarDays}
                title="No upcoming interviews"
                description="Assigned interviews will appear here once scheduled."
              />
            ) : (
              <ul className="divide-y">
                {upcoming.slice(0, 6).map((interview) => (
                  <li key={interview.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <Link
                        to={`/hiring-manager/interviews/${interview.id}`}
                        className="truncate text-sm font-medium text-foreground hover:text-primary"
                      >
                        {interview.candidateName} · {interview.jobTitle}
                      </Link>
                      <p className="truncate text-xs text-muted-foreground">
                        {interview.title} · {formatDateTime(interview.scheduledStartUtc)}
                      </p>
                    </div>
                    <InterviewStatusBadge status={interview.status} />
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>
        </div>

        <div className="flex flex-col gap-4">
          <DashboardSection
            title="Recently evaluated"
            description="Interviews you have already assessed."
          >
            {interviews.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : completedEvaluations.length === 0 ? (
              <DashboardEmptyState
                icon={CircleCheck}
                title="No evaluations yet"
                description="Your submitted evaluations will be listed here."
              />
            ) : (
              <ul className="divide-y">
                {completedEvaluations.slice(0, 6).map((interview) => (
                  <li key={interview.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <Link
                        to={`/hiring-manager/interviews/${interview.id}`}
                        className="truncate text-sm font-medium text-foreground hover:text-primary"
                      >
                        {interview.candidateName}
                      </Link>
                      <p className="truncate text-xs text-muted-foreground">{interview.jobTitle}</p>
                    </div>
                    <StatusBadge tone="success" label="Evaluated" />
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>
        </div>
      </div>
    </main>
  );
}
