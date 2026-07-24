import { Link } from 'react-router-dom';
import { ArrowRight, CalendarDays, FileText, Sparkles, User, UserPen, Search } from 'lucide-react';
import { useAuth } from '@/contexts/useAuth';
import { candidateService } from '@/services/candidateService';
import { applicationService } from '@/services/applicationService';
import { matchingService } from '@/services/matchingService';
import { interviewService } from '@/services/interviewService';
import type { CandidateProfileResponse } from '@/types/candidate';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from '@/components/dashboard/DashboardMetricCard';
import { DashboardSection } from '@/components/dashboard/DashboardSection';
import { DashboardQuickActions } from '@/components/dashboard/DashboardQuickActions';
import {
  ApplicationStatusBadge,
  InterviewStatusBadge,
  StatusBadge,
} from '@/components/dashboard/StatusBadge';
import {
  DashboardEmptyState,
  DashboardErrorState,
  DashboardListSkeleton,
  DashboardMetricsSkeleton,
} from '@/components/dashboard/DashboardStates';
import { useAsyncData, nullOn404 } from '@/components/dashboard/useAsyncData';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Progress } from '@/components/ui/progress';
import { Skeleton } from '@/components/ui/skeleton';
import { formatDate, formatDateTime, formatPercent } from '@/lib/format';

function profileCompleteness(profile: CandidateProfileResponse): { percent: number; missing: string[] } {
  const checks: Array<[boolean, string]> = [
    [Boolean(profile.headline?.trim()), 'Headline'],
    [Boolean(profile.professionalSummary?.trim()), 'Professional summary'],
    [Boolean(profile.phoneNumber?.trim()), 'Phone number'],
    [Boolean(profile.location?.trim()), 'Location'],
    [profile.yearsOfExperience > 0, 'Years of experience'],
    [profile.skills.length > 0, 'At least one skill'],
  ];
  const done = checks.filter(([ok]) => ok).length;
  return {
    percent: Math.round((done / checks.length) * 100),
    missing: checks.filter(([ok]) => !ok).map(([, label]) => label),
  };
}

export function CandidateDashboard() {
  const { user } = useAuth();

  const profile = useAsyncData(() =>
    candidateService.getMyProfile().catch((error) => nullOn404<CandidateProfileResponse>(error)),
  );
  const applications = useAsyncData(() => applicationService.getMyApplications({ page: 1, pageSize: 5 }));
  const recommendations = useAsyncData(() => matchingService.getRecommendations({ page: 1, pageSize: 4 }));
  const interviews = useAsyncData(() => interviewService.getMyInterviews({ page: 1, pageSize: 50 }));

  const now = Date.now();
  const upcoming = (interviews.data?.items ?? [])
    .filter((i) => i.status === 'Scheduled' && new Date(i.scheduledStartUtc).getTime() >= now)
    .sort((a, b) => new Date(a.scheduledStartUtc).getTime() - new Date(b.scheduledStartUtc).getTime());
  const completeness = profile.data ? profileCompleteness(profile.data) : null;

  const firstName = user?.fullName.trim().split(/\s+/)[0] ?? 'there';

  return (
    <main className="flex flex-1 flex-col gap-6 p-4 sm:p-6">
      <DashboardPageHeader
        title={`Welcome back, ${firstName}`}
        description="Track your applications, interviews and job matches in one place."
        actions={
          <DashboardQuickActions
            actions={[
              { label: 'Browse jobs', to: '/jobs', icon: Search, primary: true },
              { label: 'View recommendations', to: '/candidate/recommendations', icon: Sparkles },
            ]}
          />
        }
      />

      {/* Metrics */}
      {applications.loading || recommendations.loading || interviews.loading || profile.loading ? (
        <DashboardMetricsSkeleton />
      ) : (
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
          <DashboardMetricCard
            label="Applications"
            value={applications.data?.totalCount ?? 0}
            icon={FileText}
            hint="Total submitted"
          />
          <DashboardMetricCard
            label="Upcoming interviews"
            value={upcoming.length}
            icon={CalendarDays}
            hint="Scheduled ahead"
          />
          <DashboardMetricCard
            label="Job matches"
            value={recommendations.data?.totalCount ?? 0}
            icon={Sparkles}
            hint="From your skills"
          />
          <DashboardMetricCard
            label="Profile complete"
            value={completeness ? formatPercent(completeness.percent) : '—'}
            icon={User}
            hint={completeness ? `${completeness.missing.length} item(s) left` : 'Not created yet'}
          />
        </div>
      )}

      <div className="grid gap-4 lg:grid-cols-3">
        {/* Left column */}
        <div className="flex flex-col gap-4 lg:col-span-2">
          <DashboardSection
            title="Recent applications"
            description="Your latest submissions and their current status."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/candidate/applications">
                  View all <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {applications.loading ? (
              <DashboardListSkeleton />
            ) : applications.error ? (
              <DashboardErrorState message={applications.error} />
            ) : (applications.data?.items.length ?? 0) === 0 ? (
              <DashboardEmptyState
                icon={FileText}
                title="No applications yet"
                description="Find a role that fits and submit your first application."
                action={
                  <Button asChild size="sm">
                    <Link to="/jobs">Browse jobs</Link>
                  </Button>
                }
              />
            ) : (
              <ul className="divide-y">
                {applications.data?.items.map((app) => (
                  <li key={app.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <Link
                        to={`/candidate/applications/${app.id}`}
                        className="truncate text-sm font-medium text-foreground hover:text-primary"
                      >
                        {app.jobTitle}
                      </Link>
                      <p className="truncate text-xs text-muted-foreground">
                        {app.organizationName} · applied {formatDate(app.appliedAtUtc)}
                      </p>
                    </div>
                    <ApplicationStatusBadge status={app.status} />
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>

          <DashboardSection
            title="Upcoming interviews"
            description="Interviews scheduled for your applications."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/candidate/interviews">
                  View all <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {interviews.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : interviews.error ? (
              <DashboardErrorState message={interviews.error} />
            ) : upcoming.length === 0 ? (
              <DashboardEmptyState
                icon={CalendarDays}
                title="No upcoming interviews"
                description="When an interview is scheduled, it will appear here."
              />
            ) : (
              <ul className="divide-y">
                {upcoming.slice(0, 5).map((interview) => (
                  <li key={interview.id} className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                    <div className="min-w-0">
                      <Link
                        to={`/candidate/interviews/${interview.id}`}
                        className="truncate text-sm font-medium text-foreground hover:text-primary"
                      >
                        {interview.title} · {interview.jobTitle}
                      </Link>
                      <p className="truncate text-xs text-muted-foreground">
                        {interview.organizationName} · {formatDateTime(interview.scheduledStartUtc)}
                      </p>
                    </div>
                    <InterviewStatusBadge status={interview.status} />
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>
        </div>

        {/* Right column */}
        <div className="flex flex-col gap-4">
          <DashboardSection
            title="Profile completeness"
            description="A complete profile improves your job matches."
          >
            {profile.loading ? (
              <div className="space-y-3">
                <Skeleton className="h-2 w-full" />
                <Skeleton className="h-4 w-2/3" />
              </div>
            ) : profile.error ? (
              <DashboardErrorState message={profile.error} />
            ) : !profile.data || !completeness ? (
              <DashboardEmptyState
                icon={UserPen}
                title="Create your profile"
                description="Add your headline, experience and skills to get started."
                action={
                  <Button asChild size="sm">
                    <Link to="/candidate/profile">Create profile</Link>
                  </Button>
                }
              />
            ) : (
              <div className="space-y-3">
                <div className="flex items-center justify-between text-sm">
                  <span className="text-muted-foreground">Complete</span>
                  <span className="font-semibold tabular-nums">{formatPercent(completeness.percent)}</span>
                </div>
                <Progress value={completeness.percent} />
                {completeness.missing.length > 0 ? (
                  <p className="text-xs text-muted-foreground">
                    Still to add: {completeness.missing.join(', ')}.
                  </p>
                ) : (
                  <p className="text-xs text-muted-foreground">Your profile is complete.</p>
                )}
                <Button asChild variant="outline" size="sm">
                  <Link to="/candidate/profile">
                    Update profile <UserPen className="size-4" />
                  </Link>
                </Button>
              </div>
            )}
          </DashboardSection>

          <DashboardSection
            title="Recommended for you"
            description="Roles matched to your skills."
            action={
              <Button asChild variant="ghost" size="sm">
                <Link to="/candidate/recommendations">
                  More <ArrowRight className="size-4" />
                </Link>
              </Button>
            }
          >
            {recommendations.loading ? (
              <DashboardListSkeleton rows={2} />
            ) : recommendations.error ? (
              <DashboardErrorState message={recommendations.error} />
            ) : (recommendations.data?.items.length ?? 0) === 0 ? (
              <DashboardEmptyState
                icon={Sparkles}
                title="No matches yet"
                description="Add more skills to your profile to surface recommendations."
              />
            ) : (
              <ul className="space-y-3">
                {recommendations.data?.items.map((rec) => (
                  <li key={rec.jobPostingId}>
                    <Link
                      to={`/jobs/${rec.jobPostingId}/match`}
                      className="flex items-center justify-between gap-3 rounded-lg border p-3 hover:border-primary/40 hover:bg-accent"
                    >
                      <div className="min-w-0">
                        <p className="truncate text-sm font-medium text-foreground">{rec.jobTitle}</p>
                        <p className="truncate text-xs text-muted-foreground">{rec.organizationName}</p>
                      </div>
                      <StatusBadge tone="info" label={`${formatPercent(rec.score)} match`} />
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </DashboardSection>

          <DashboardSection title="Your skills" description="Skills on your candidate profile.">
            {profile.loading ? (
              <DashboardListSkeleton rows={1} />
            ) : !profile.data || profile.data.skills.length === 0 ? (
              <DashboardEmptyState
                icon={User}
                title="No skills added"
                description="Add skills to strengthen your matches."
                action={
                  <Button asChild size="sm" variant="outline">
                    <Link to="/candidate/profile">Add skills</Link>
                  </Button>
                }
              />
            ) : (
              <div className="flex flex-wrap gap-2">
                {profile.data.skills.map((skill) => (
                  <Badge key={skill.skillId} variant="secondary" className="font-normal">
                    {skill.skillName}
                    <span className="text-muted-foreground">· {skill.proficiencyLevel}</span>
                  </Badge>
                ))}
              </div>
            )}
          </DashboardSection>
        </div>
      </div>
    </main>
  );
}
