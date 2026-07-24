import { useCallback } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  BarChart3,
  Briefcase,
  CalendarClock,
  CheckCircle2,
  FileText,
  FolderOpen,
  Layers,
  Plus,
  Users,
} from 'lucide-react';
import { analyticsService } from '@/services/analyticsService';
import { jobService } from '@/services/jobService';
import type { RecruiterAnalyticsOverview, StatusCount } from '@/types/analytics';
import type { RecruiterJobResponse } from '@/types/job';
import { EMPLOYMENT_TYPE_LABELS, WORKPLACE_TYPE_LABELS } from '@/types/job';
import type { ApplicationStatus } from '@/types/application';
import { APPLICATION_STATUS_LABELS } from '@/types/application';
import { formatDate } from '@/utils/jobFormat';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from './DashboardMetricCard';
import { DashboardSection } from './DashboardSection';
import { DashboardEmptyState } from './DashboardEmptyState';
import { DashboardErrorState } from './DashboardErrorState';
import { DashboardSkeleton } from './DashboardSkeleton';
import { DashboardQuickActions } from './DashboardQuickActions';
import { StatusBadge, jobTone } from './StatusBadge';
import { useDashboardData } from './useDashboardData';
import { Progress } from '@/components/ui/progress';
import { Button } from '@/components/ui/button';

interface RecruiterDashboardData {
  overview: RecruiterAnalyticsOverview;
  jobs: RecruiterJobResponse[];
}

/** Ordered funnel stages (progression only; terminal statuses shown separately). */
const FUNNEL_STAGES: ApplicationStatus[] = [
  'Submitted',
  'UnderReview',
  'Shortlisted',
  'InterviewScheduled',
  'Selected',
];

function countFor(counts: StatusCount[], status: string): number {
  return counts.find((entry) => entry.status === status)?.count ?? 0;
}

export function RecruiterDashboard() {
  const loader = useCallback(async (): Promise<RecruiterDashboardData> => {
    const [overview, jobs] = await Promise.all([
      analyticsService.getRecruiterOverview(),
      jobService.listMyJobs(),
    ]);
    return { overview, jobs };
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
        <DashboardPageHeader title="Recruitment overview" />
        <DashboardErrorState message={error ?? 'No data available.'} onRetry={reload} />
      </main>
    );
  }

  const { overview, jobs } = data;
  const publishedJobs = jobs.filter((job) => job.status === 'Published');
  const draftJobs = jobs.filter((job) => job.status === 'Draft');
  const funnelMax = Math.max(1, ...FUNNEL_STAGES.map((status) => countFor(overview.applicationsByStatus, status)));

  const quickActions = [
    { title: 'Create a job', description: 'Post a new vacancy', to: '/recruiter/jobs/new', icon: Plus },
    { title: 'Manage jobs', description: 'Edit, publish, review applicants', to: '/recruiter/jobs', icon: Briefcase },
    { title: 'Hiring analytics', description: 'Your jobs and outcomes', to: '/recruiter/analytics', icon: BarChart3 },
    { title: 'Browse jobs', description: 'See published roles', to: '/jobs', icon: FolderOpen },
  ];

  return (
    <main className="flex flex-1 flex-col gap-6">
      <DashboardPageHeader
        eyebrow="Recruiter"
        title="Recruitment overview"
        description="A summary of the jobs you own, applicants in your pipeline and interview activity. All figures cover only jobs you created."
        actions={
          <>
            <Button asChild variant="outline">
              <Link to="/recruiter/analytics">
                <BarChart3 />
                Analytics
              </Link>
            </Button>
            <Button asChild>
              <Link to="/recruiter/jobs/new">
                <Plus />
                Create job
              </Link>
            </Button>
          </>
        }
      />

      <section aria-label="Key figures" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <DashboardMetricCard
          label="Published jobs"
          value={overview.publishedJobs}
          icon={Briefcase}
          tone="success"
          hint={`${overview.totalJobs} total · ${overview.draftJobs} draft`}
        />
        <DashboardMetricCard
          label="Applications"
          value={overview.totalApplications}
          icon={FileText}
          tone="info"
          hint="Across your jobs"
        />
        <DashboardMetricCard
          label="Selected candidates"
          value={overview.selectedCandidates}
          icon={CheckCircle2}
          tone="success"
        />
        <DashboardMetricCard
          label="Scheduled interviews"
          value={overview.scheduledInterviews}
          icon={CalendarClock}
          tone="teal"
          hint={`${overview.completedInterviews} completed`}
        />
      </section>

      <div className="grid gap-6 lg:grid-cols-2">
        <DashboardSection
          title="Hiring funnel"
          description="Applicants at each stage across all of your jobs."
        >
          {overview.totalApplications === 0 ? (
            <DashboardEmptyState
              icon={Layers}
              title="No applicants yet"
              description="Once candidates apply to your published jobs, your pipeline will appear here."
            />
          ) : (
            <ul className="flex flex-col gap-3">
              {FUNNEL_STAGES.map((status) => {
                const count = countFor(overview.applicationsByStatus, status);
                return (
                  <li key={status} className="grid grid-cols-[8rem_1fr_2.5rem] items-center gap-3">
                    <span className="text-sm text-foreground">{APPLICATION_STATUS_LABELS[status]}</span>
                    <Progress
                      value={(count / funnelMax) * 100}
                      className="h-2.5"
                      aria-label={`${APPLICATION_STATUS_LABELS[status]}: ${count}`}
                    />
                    <span className="text-right text-sm font-semibold tabular-nums text-foreground">
                      {count}
                    </span>
                  </li>
                );
              })}
            </ul>
          )}
        </DashboardSection>

        <DashboardSection
          title="Top jobs by applications"
          description="Where applicant interest is concentrated."
          action={
            <Button asChild variant="ghost" size="sm">
              <Link to="/recruiter/analytics">
                Analytics
                <ArrowRight />
              </Link>
            </Button>
          }
        >
          {overview.topJobsByApplications.length === 0 ? (
            <DashboardEmptyState
              icon={BarChart3}
              title="No application data yet"
              description="Publish a job and start receiving applicants to see your busiest roles."
            />
          ) : (
            <ul className="flex flex-col divide-y divide-border">
              {overview.topJobsByApplications.slice(0, 5).map((job) => (
                <li key={job.jobPostingId} className="py-3 first:pt-0 last:pb-0">
                  <Link
                    to={`/recruiter/analytics/jobs/${job.jobPostingId}`}
                    className="flex items-center justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    <span className="min-w-0 truncate text-sm font-medium text-foreground">
                      {job.jobTitle}
                    </span>
                    <span className="shrink-0 text-sm text-muted-foreground tabular-nums">
                      {job.applicationCount} application{job.applicationCount === 1 ? '' : 's'}
                    </span>
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </DashboardSection>
      </div>

      <DashboardSection
        title="Active vacancies"
        description="Your currently published roles."
        action={
          <Button asChild variant="ghost" size="sm">
            <Link to="/recruiter/jobs">
              Manage jobs
              <ArrowRight />
            </Link>
          </Button>
        }
      >
        {jobs.length === 0 ? (
          <DashboardEmptyState
            icon={Briefcase}
            title="No jobs yet"
            description="Create your first job posting to start attracting candidates."
            action={
              <Button asChild>
                <Link to="/recruiter/jobs/new">
                  <Plus />
                  Create job
                </Link>
              </Button>
            }
          />
        ) : publishedJobs.length === 0 ? (
          <DashboardEmptyState
            icon={Briefcase}
            title="No published jobs"
            description={`You have ${draftJobs.length} draft job${draftJobs.length === 1 ? '' : 's'}. Publish a job to make it visible to candidates.`}
            action={
              <Button asChild variant="outline" size="sm">
                <Link to="/recruiter/jobs">Go to my jobs</Link>
              </Button>
            }
          />
        ) : (
          <ul className="flex flex-col divide-y divide-border">
            {publishedJobs.slice(0, 6).map((job) => (
              <li key={job.id} className="py-3 first:pt-0 last:pb-0">
                <Link
                  to={`/recruiter/jobs/${job.id}/applications`}
                  className="flex items-start justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-foreground">{job.title}</p>
                    <p className="truncate text-xs text-muted-foreground">
                      {job.organizationName} · {job.departmentName} ·{' '}
                      {WORKPLACE_TYPE_LABELS[job.workplaceType]} ·{' '}
                      {EMPLOYMENT_TYPE_LABELS[job.employmentType]}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      Published {formatDate(job.publishedAtUtc)}
                    </p>
                  </div>
                  <StatusBadge tone={jobTone(job.status)}>{job.status}</StatusBadge>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </DashboardSection>

      <DashboardSection
        title="Interviews & evaluations"
        description="Interview activity across your jobs."
      >
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <DashboardMetricCard label="Scheduled" value={overview.scheduledInterviews} icon={CalendarClock} tone="info" />
          <DashboardMetricCard label="Completed" value={overview.completedInterviews} icon={CheckCircle2} tone="success" />
          <DashboardMetricCard label="Cancelled" value={overview.cancelledInterviews} icon={CalendarClock} tone="neutral" />
          <DashboardMetricCard label="Evaluations" value={overview.evaluationsSubmitted} icon={Users} tone="purple" />
        </div>
      </DashboardSection>

      <DashboardSection title="Quick actions" description="Common recruiter tasks.">
        <DashboardQuickActions actions={quickActions} />
      </DashboardSection>
    </main>
  );
}
