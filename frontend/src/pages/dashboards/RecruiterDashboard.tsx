import { Link } from 'react-router-dom';
import {
  ArrowRight,
  BarChart3,
  Briefcase,
  CalendarDays,
  CircleCheck,
  FileText,
  Plus,
} from 'lucide-react';
import { analyticsService } from '@/services/analyticsService';
import { jobService } from '@/services/jobService';
import { APPLICATION_STATUS_LABELS } from '@/types/application';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from '@/components/dashboard/DashboardMetricCard';
import { DashboardSection } from '@/components/dashboard/DashboardSection';
import { DashboardQuickActions } from '@/components/dashboard/DashboardQuickActions';
import { StatusBreakdownList } from '@/components/dashboard/StatusBreakdownList';
import { JobStatusBadge } from '@/components/dashboard/StatusBadge';
import {
  DashboardEmptyState,
  DashboardErrorState,
  DashboardListSkeleton,
  DashboardMetricsSkeleton,
} from '@/components/dashboard/DashboardStates';
import { useAsyncData } from '@/components/dashboard/useAsyncData';
import { Button } from '@/components/ui/button';
import { formatDate } from '@/lib/format';

const JOB_STATUS_LABELS = { Draft: 'Draft', Published: 'Published', Closed: 'Closed', Archived: 'Archived' };

export function RecruiterDashboard() {
  const overview = useAsyncData(() => analyticsService.getRecruiterOverview());
  const jobs = useAsyncData(() => jobService.listMyJobs());

  const activeVacancies = (jobs.data ?? [])
    .filter((job) => job.status === 'Published')
    .sort((a, b) => new Date(b.updatedAtUtc).getTime() - new Date(a.updatedAtUtc).getTime())
    .slice(0, 5);

  return (
    <main className="flex flex-1 flex-col gap-6 p-4 sm:p-6">
      <DashboardPageHeader
        title="Recruitment overview"
        description="Your vacancies, applicants and interviews at a glance."
        actions={
          <DashboardQuickActions
            actions={[
              { label: 'Create job', to: '/recruiter/jobs/new', icon: Plus, primary: true },
              { label: 'Manage jobs', to: '/recruiter/jobs', icon: Briefcase },
              { label: 'Analytics', to: '/recruiter/analytics', icon: BarChart3 },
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
            label="Published jobs"
            value={overview.data.publishedJobs}
            icon={Briefcase}
            hint={`${overview.data.draftJobs} draft · ${overview.data.closedJobs} closed`}
          />
          <DashboardMetricCard
            label="Total applications"
            value={overview.data.totalApplications}
            icon={FileText}
            hint="Across your jobs"
          />
          <DashboardMetricCard
            label="Scheduled interviews"
            value={overview.data.scheduledInterviews}
            icon={CalendarDays}
            hint={`${overview.data.completedInterviews} completed`}
          />
          <DashboardMetricCard
            label="Selected candidates"
            value={overview.data.selectedCandidates}
            icon={CircleCheck}
            hint={`${overview.data.evaluationsSubmitted} evaluations`}
          />
        </div>
      ) : null}

      <div className="grid gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-4 lg:col-span-2">
          <DashboardSection
            title="Application pipeline"
            description="Current applications by stage across all your jobs."
          >
            {overview.loading ? (
              <DashboardListSkeleton />
            ) : overview.error ? (
              <DashboardErrorState message={overview.error} />
            ) : (
              <StatusBreakdownList
                counts={overview.data?.applicationsByStatus ?? []}
                labelMap={APPLICATION_STATUS_LABELS}
                emptyLabel="No applications received yet."
              />
            )}
          </DashboardSection>

          <DashboardSection
            title="Active vacancies"
            description="Your currently published roles."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/recruiter/jobs">
                  Manage <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {jobs.loading ? (
              <DashboardListSkeleton />
            ) : jobs.error ? (
              <DashboardErrorState message={jobs.error} />
            ) : activeVacancies.length === 0 ? (
              <DashboardEmptyState
                icon={Briefcase}
                title="No published vacancies"
                description="Create and publish a job to start receiving applications."
                action={
                  <Button asChild size="sm">
                    <Link to="/recruiter/jobs/new">Create job</Link>
                  </Button>
                }
              />
            ) : (
              <ul className="divide-y">
                {activeVacancies.map((job) => (
                  <li key={job.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <Link
                        to={`/recruiter/jobs/${job.id}/applications`}
                        className="truncate text-sm font-medium text-foreground hover:text-primary"
                      >
                        {job.title}
                      </Link>
                      <p className="truncate text-xs text-muted-foreground">
                        {job.departmentName} · updated {formatDate(job.updatedAtUtc)}
                      </p>
                    </div>
                    <JobStatusBadge status={job.status} />
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>
        </div>

        <div className="flex flex-col gap-4">
          <DashboardSection title="Jobs by status" description="How your jobs are distributed.">
            {overview.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : (
              <StatusBreakdownList
                counts={overview.data?.jobsByStatus ?? []}
                labelMap={JOB_STATUS_LABELS}
                emptyLabel="You haven't created any jobs yet."
              />
            )}
          </DashboardSection>

          <DashboardSection
            title="Top jobs by applications"
            description="Where candidate interest is concentrated."
          >
            {overview.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : (overview.data?.topJobsByApplications.length ?? 0) === 0 ? (
              <DashboardEmptyState
                icon={FileText}
                title="No applications yet"
                description="Applications will rank your jobs here."
              />
            ) : (
              <ul className="space-y-2.5">
                {overview.data?.topJobsByApplications.map((job) => (
                  <li key={job.jobPostingId} className="flex items-center justify-between gap-3">
                    <Link
                      to={`/recruiter/jobs/${job.jobPostingId}/applications`}
                      className="truncate text-sm text-foreground hover:text-primary"
                    >
                      {job.jobTitle}
                    </Link>
                    <span className="shrink-0 text-sm font-semibold tabular-nums">
                      {job.applicationCount}
                    </span>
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
