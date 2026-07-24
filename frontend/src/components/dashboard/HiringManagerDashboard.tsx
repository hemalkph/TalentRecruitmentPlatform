import { useCallback } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  Briefcase,
  CalendarClock,
  CheckCircle2,
  ClipboardCheck,
  ClipboardList,
  Star,
  Users,
} from 'lucide-react';
import { useAuth } from '@/contexts/useAuth';
import { interviewService } from '@/services/interviewService';
import type { HiringManagerInterviewListItem } from '@/types/interview';
import { INTERVIEW_MODE_LABELS } from '@/types/interview';
import { formatDateTime } from '@/utils/jobFormat';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from './DashboardMetricCard';
import { DashboardSection } from './DashboardSection';
import { DashboardEmptyState } from './DashboardEmptyState';
import { DashboardErrorState } from './DashboardErrorState';
import { DashboardSkeleton } from './DashboardSkeleton';
import { DashboardQuickActions } from './DashboardQuickActions';
import { InterviewStatusBadge, StatusBadge } from './StatusBadge';
import { useDashboardData } from './useDashboardData';
import { Button } from '@/components/ui/button';

function firstName(fullName: string | undefined): string {
  if (!fullName) return 'there';
  return fullName.trim().split(/\s+/)[0] || 'there';
}

function byStartAsc(a: HiringManagerInterviewListItem, b: HiringManagerInterviewListItem) {
  return new Date(a.scheduledStartUtc).getTime() - new Date(b.scheduledStartUtc).getTime();
}
function byStartDesc(a: HiringManagerInterviewListItem, b: HiringManagerInterviewListItem) {
  return new Date(b.scheduledStartUtc).getTime() - new Date(a.scheduledStartUtc).getTime();
}

export function HiringManagerDashboard() {
  const { user } = useAuth();

  const loader = useCallback(async () => {
    // A single wide page is enough for a summary; the full list lives on the
    // assigned-interviews page.
    return interviewService.getAssignedInterviews({ page: 1, pageSize: 100 });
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
        <DashboardPageHeader title="Interview workspace" />
        <DashboardErrorState message={error ?? 'No data available.'} onRetry={reload} />
      </main>
    );
  }

  const items = data.items;
  const now = Date.now();
  const upcoming = items
    .filter((interview) => interview.status === 'Scheduled' && new Date(interview.scheduledStartUtc).getTime() >= now)
    .sort(byStartAsc);
  const needsEvaluation = items
    .filter((interview) => interview.status === 'Completed' && !interview.hasEvaluation)
    .sort(byStartDesc);
  const completedEvaluations = items.filter((interview) => interview.hasEvaluation).sort(byStartDesc);

  const quickActions = [
    { title: 'Assigned interviews', description: 'Your full interview list', to: '/hiring-manager/interviews', icon: CalendarClock },
    { title: 'Browse jobs', description: 'See published roles', to: '/jobs', icon: Briefcase },
  ];

  return (
    <main className="flex flex-1 flex-col gap-6">
      <DashboardPageHeader
        eyebrow="Hiring manager"
        title={`Good to see you, ${firstName(user?.fullName)}`}
        description="Your assigned interviews and the evaluations waiting on your input."
        actions={
          <Button asChild>
            <Link to="/hiring-manager/interviews">
              <CalendarClock />
              Assigned interviews
            </Link>
          </Button>
        }
      />

      <section aria-label="Key figures" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <DashboardMetricCard
          label="Assigned interviews"
          value={data.totalCount}
          icon={CalendarClock}
          tone="info"
        />
        <DashboardMetricCard label="Upcoming" value={upcoming.length} icon={CalendarClock} tone="teal" />
        <DashboardMetricCard
          label="Awaiting evaluation"
          value={needsEvaluation.length}
          icon={ClipboardList}
          tone={needsEvaluation.length > 0 ? 'warning' : 'neutral'}
          hint={needsEvaluation.length > 0 ? 'Needs your input' : 'All caught up'}
        />
        <DashboardMetricCard
          label="Evaluations submitted"
          value={completedEvaluations.length}
          icon={CheckCircle2}
          tone="success"
        />
      </section>

      {items.length === 0 ? (
        <DashboardSection title="Assigned interviews">
          <DashboardEmptyState
            icon={CalendarClock}
            title="No interviews assigned"
            description="When a recruiter assigns you to an interview, it will appear here for you to prepare and evaluate."
          />
        </DashboardSection>
      ) : (
        <>
          <DashboardSection
            title="Evaluations requiring attention"
            description="Completed interviews that still need your evaluation."
          >
            {needsEvaluation.length === 0 ? (
              <DashboardEmptyState
                icon={ClipboardCheck}
                title="Nothing waiting on you"
                description="You have submitted evaluations for all of your completed interviews."
              />
            ) : (
              <ul className="flex flex-col divide-y divide-border">
                {needsEvaluation.slice(0, 5).map((interview) => (
                  <li
                    key={interview.id}
                    className="flex flex-col gap-2 py-3 first:pt-0 last:pb-0 sm:flex-row sm:items-center sm:justify-between"
                  >
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-foreground">
                        {interview.candidateName} · {interview.jobTitle}
                      </p>
                      <p className="truncate text-xs text-muted-foreground">
                        Round {interview.roundNumber} · {interview.title} ·{' '}
                        {formatDateTime(interview.scheduledStartUtc)}
                      </p>
                    </div>
                    <div className="flex items-center gap-2">
                      <StatusBadge tone="warning">Evaluation due</StatusBadge>
                      <Button asChild size="sm">
                        <Link to={`/hiring-manager/interviews/${interview.id}/evaluate`}>
                          Evaluate
                          <ArrowRight />
                        </Link>
                      </Button>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>

          <div className="grid gap-6 lg:grid-cols-2">
            <DashboardSection
              title="Upcoming schedule"
              description="Your next scheduled interviews."
              action={
                <Button asChild variant="ghost" size="sm">
                  <Link to="/hiring-manager/interviews">
                    View all
                    <ArrowRight />
                  </Link>
                </Button>
              }
            >
              {upcoming.length === 0 ? (
                <DashboardEmptyState
                  icon={CalendarClock}
                  title="No upcoming interviews"
                  description="Interviews scheduled for you will appear here."
                />
              ) : (
                <ul className="flex flex-col divide-y divide-border">
                  {upcoming.slice(0, 5).map((interview) => (
                    <li key={interview.id} className="py-3 first:pt-0 last:pb-0">
                      <Link
                        to={`/hiring-manager/interviews/${interview.id}`}
                        className="flex items-start justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                      >
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium text-foreground">
                            {interview.candidateName} · {interview.jobTitle}
                          </p>
                          <p className="truncate text-xs text-muted-foreground">
                            {formatDateTime(interview.scheduledStartUtc)} ·{' '}
                            {INTERVIEW_MODE_LABELS[interview.mode]}
                          </p>
                        </div>
                        <InterviewStatusBadge status={interview.status} />
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </DashboardSection>

            <DashboardSection
              title="Recently evaluated"
              description="Candidates you have already assessed."
            >
              {completedEvaluations.length === 0 ? (
                <DashboardEmptyState
                  icon={Star}
                  title="No evaluations yet"
                  description="Evaluations you submit will be listed here for reference."
                />
              ) : (
                <ul className="flex flex-col divide-y divide-border">
                  {completedEvaluations.slice(0, 5).map((interview) => (
                    <li key={interview.id} className="py-3 first:pt-0 last:pb-0">
                      <Link
                        to={`/hiring-manager/interviews/${interview.id}`}
                        className="flex items-start justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                      >
                        <div className="min-w-0">
                          <p className="truncate text-sm font-medium text-foreground">
                            {interview.candidateName} · {interview.jobTitle}
                          </p>
                          <p className="truncate text-xs text-muted-foreground">
                            Round {interview.roundNumber} · {formatDateTime(interview.scheduledStartUtc)}
                          </p>
                        </div>
                        <StatusBadge tone="success" withDot={false}>
                          <Users className="size-3" aria-hidden="true" />
                          Evaluated
                        </StatusBadge>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </DashboardSection>
          </div>
        </>
      )}

      <DashboardSection title="Quick actions" description="Where you work most.">
        <DashboardQuickActions actions={quickActions} />
      </DashboardSection>
    </main>
  );
}
