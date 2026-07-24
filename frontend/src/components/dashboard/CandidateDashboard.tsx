import { useCallback } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  Briefcase,
  CalendarClock,
  CheckCircle2,
  Circle,
  ClipboardList,
  FileText,
  GraduationCap,
  MapPin,
  Sparkles,
  Target,
  User,
} from 'lucide-react';
import { useAuth } from '@/contexts/useAuth';
import { candidateService } from '@/services/candidateService';
import { applicationService } from '@/services/applicationService';
import { matchingService } from '@/services/matchingService';
import { interviewService } from '@/services/interviewService';
import { ApiError } from '@/services/apiClient';
import type { CandidateProfileResponse } from '@/types/candidate';
import type { CandidateApplicationListItem } from '@/types/application';
import type { JobRecommendationListItem } from '@/types/matching';
import type { CandidateInterviewListItem } from '@/types/interview';
import type { PagedResponse } from '@/types/job';
import { INTERVIEW_MODE_LABELS } from '@/types/interview';
import { formatDate, formatDateTime } from '@/utils/jobFormat';
import { DashboardPageHeader } from '@/components/layout/DashboardPageHeader';
import { DashboardMetricCard } from './DashboardMetricCard';
import { DashboardSection } from './DashboardSection';
import { DashboardEmptyState } from './DashboardEmptyState';
import { DashboardErrorState } from './DashboardErrorState';
import { DashboardSkeleton } from './DashboardSkeleton';
import { DashboardQuickActions } from './DashboardQuickActions';
import { ApplicationStatusBadge, InterviewStatusBadge, StatusBadge } from './StatusBadge';
import { useDashboardData } from './useDashboardData';
import { Progress } from '@/components/ui/progress';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';

interface CandidateDashboardData {
  profile: CandidateProfileResponse | null;
  profileMissing: boolean;
  applications: PagedResponse<CandidateApplicationListItem>;
  recommendations: PagedResponse<JobRecommendationListItem>;
  interviews: PagedResponse<CandidateInterviewListItem>;
}

function emptyPage<T>(): PagedResponse<T> {
  return { items: [], page: 1, pageSize: 0, totalCount: 0, totalPages: 0 };
}

function firstName(fullName: string | undefined): string {
  if (!fullName) return 'there';
  return fullName.trim().split(/\s+/)[0] || 'there';
}

/** Profile-completeness checklist — an honest count of filled profile fields. */
function completenessChecklist(profile: CandidateProfileResponse) {
  return [
    { label: 'Add a headline', done: profile.headline.trim().length > 0 },
    { label: 'Write a professional summary', done: profile.professionalSummary.trim().length > 0 },
    { label: 'Add your location', done: profile.location.trim().length > 0 },
    { label: 'Add a phone number', done: profile.phoneNumber.trim().length > 0 },
    { label: 'Add at least 3 skills', done: profile.skills.length >= 3 },
  ];
}

export function CandidateDashboard() {
  const { user } = useAuth();

  const loader = useCallback(async (): Promise<CandidateDashboardData> => {
    const [profileR, applicationsR, recommendationsR, interviewsR] = await Promise.allSettled([
      candidateService.getMyProfile(),
      applicationService.getMyApplications({ page: 1, pageSize: 5 }),
      matchingService.getRecommendations({ page: 1, pageSize: 4 }),
      interviewService.getMyInterviews({ status: 'Scheduled', page: 1, pageSize: 20 }),
    ]);

    // Treat a 404 on the profile as "not created yet"; a real failure only errors
    // the whole dashboard when every section also failed.
    let profile: CandidateProfileResponse | null = null;
    let profileMissing = false;
    if (profileR.status === 'fulfilled') {
      profile = profileR.value;
    } else if (profileR.reason instanceof ApiError && profileR.reason.status === 404) {
      profileMissing = true;
    }

    const allFailed =
      profileR.status === 'rejected' &&
      !profileMissing &&
      applicationsR.status === 'rejected' &&
      recommendationsR.status === 'rejected' &&
      interviewsR.status === 'rejected';
    if (allFailed) throw profileR.reason;

    return {
      profile,
      profileMissing,
      applications: applicationsR.status === 'fulfilled' ? applicationsR.value : emptyPage(),
      recommendations:
        recommendationsR.status === 'fulfilled' ? recommendationsR.value : emptyPage(),
      interviews: interviewsR.status === 'fulfilled' ? interviewsR.value : emptyPage(),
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
        <DashboardPageHeader title="Your dashboard" />
        <DashboardErrorState message={error ?? 'No data available.'} onRetry={reload} />
      </main>
    );
  }

  const { profile, profileMissing, applications, recommendations, interviews } = data;

  const now = Date.now();
  const upcomingInterviews = [...interviews.items]
    .filter((interview) => new Date(interview.scheduledStartUtc).getTime() >= now)
    .sort(
      (a, b) =>
        new Date(a.scheduledStartUtc).getTime() - new Date(b.scheduledStartUtc).getTime(),
    );

  const checklist = profile ? completenessChecklist(profile) : [];
  const completedCount = checklist.filter((item) => item.done).length;
  const completeness = checklist.length
    ? Math.round((completedCount / checklist.length) * 100)
    : 0;

  const topSkills = profile
    ? [...profile.skills].sort((a, b) => b.yearsOfExperience - a.yearsOfExperience).slice(0, 8)
    : [];

  const quickActions = [
    { title: 'Complete your profile', description: 'Headline, summary and skills', to: '/candidate/profile', icon: User },
    { title: 'Browse jobs', description: 'Find open roles to apply to', to: '/jobs', icon: Briefcase },
    { title: 'Recommended for you', description: 'Roles matched to your skills', to: '/candidate/recommendations', icon: Sparkles },
    { title: 'Track applications', description: 'Statuses and history', to: '/candidate/applications', icon: FileText },
    { title: 'My interviews', description: 'Upcoming and past', to: '/candidate/interviews', icon: CalendarClock },
  ];

  return (
    <main className="flex flex-1 flex-col gap-6">
      <DashboardPageHeader
        eyebrow="Candidate"
        title={`Welcome back, ${firstName(user?.fullName)}`}
        description="Track your applications, review roles matched to your skills and keep on top of upcoming interviews."
        actions={
          <Button asChild>
            <Link to="/candidate/recommendations">
              <Sparkles />
              View recommendations
            </Link>
          </Button>
        }
      />

      <section aria-label="Key figures" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <DashboardMetricCard
          label="Profile complete"
          value={profile ? `${completeness}%` : '—'}
          icon={Target}
          tone={completeness >= 80 ? 'success' : 'primary'}
          hint={profile ? `${completedCount} of ${checklist.length} steps done` : 'Not created yet'}
        />
        <DashboardMetricCard
          label="Applications"
          value={applications.totalCount}
          icon={FileText}
          tone="info"
          hint="Total submitted"
        />
        <DashboardMetricCard
          label="Recommended jobs"
          value={recommendations.totalCount}
          icon={Sparkles}
          tone="purple"
          hint="Matched to your skills"
        />
        <DashboardMetricCard
          label="Scheduled interviews"
          value={interviews.totalCount}
          icon={CalendarClock}
          tone="teal"
          hint={`${upcomingInterviews.length} still upcoming`}
        />
      </section>

      {profileMissing ? (
        <DashboardSection
          title="Set up your candidate profile"
          description="Create your profile so recruiters can find you and we can match you to roles."
        >
          <DashboardEmptyState
            icon={User}
            title="No profile yet"
            description="Add a headline, a short summary and your skills to start getting job recommendations."
            action={
              <Button asChild>
                <Link to="/candidate/profile">
                  Create profile
                  <ArrowRight />
                </Link>
              </Button>
            }
          />
        </DashboardSection>
      ) : profile ? (
        <DashboardSection
          title="Profile completeness"
          description="A complete profile improves your job matches."
          action={
            <Button asChild variant="outline" size="sm">
              <Link to="/candidate/profile">Edit profile</Link>
            </Button>
          }
        >
          <div className="space-y-4">
            <div className="flex items-center gap-4">
              <Progress value={completeness} className="h-2" aria-label="Profile completeness" />
              <span className="text-sm font-semibold tabular-nums text-foreground">
                {completeness}%
              </span>
            </div>
            <ul className="grid gap-2 sm:grid-cols-2">
              {checklist.map((item) => (
                <li key={item.label} className="flex items-center gap-2 text-sm">
                  {item.done ? (
                    <CheckCircle2 className="size-4 shrink-0 text-success-foreground" aria-hidden="true" />
                  ) : (
                    <Circle className="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
                  )}
                  <span className={item.done ? 'text-muted-foreground line-through' : 'text-foreground'}>
                    {item.label}
                  </span>
                  <span className="sr-only">{item.done ? '(done)' : '(to do)'}</span>
                </li>
              ))}
            </ul>
          </div>
        </DashboardSection>
      ) : null}

      <div className="grid gap-6 lg:grid-cols-2">
        <DashboardSection
          title="Recent applications"
          description="Your latest submissions and their status."
          action={
            applications.items.length > 0 ? (
              <Button asChild variant="ghost" size="sm">
                <Link to="/candidate/applications">
                  View all
                  <ArrowRight />
                </Link>
              </Button>
            ) : undefined
          }
        >
          {applications.items.length === 0 ? (
            <DashboardEmptyState
              icon={FileText}
              title="No applications yet"
              description="When you apply to a job it will appear here so you can track its progress."
              action={
                <Button asChild variant="outline" size="sm">
                  <Link to="/jobs">Browse jobs</Link>
                </Button>
              }
            />
          ) : (
            <ul className="flex flex-col divide-y divide-border">
              {applications.items.map((application) => (
                <li key={application.id} className="py-3 first:pt-0 last:pb-0">
                  <Link
                    to={`/candidate/applications/${application.id}`}
                    className="flex items-start justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-foreground">
                        {application.jobTitle}
                      </p>
                      <p className="truncate text-xs text-muted-foreground">
                        {application.organizationName} · applied {formatDate(application.appliedAtUtc)}
                      </p>
                    </div>
                    <ApplicationStatusBadge status={application.status} />
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </DashboardSection>

        <DashboardSection
          title="Upcoming interviews"
          description="Interviews scheduled with hiring teams."
          action={
            interviews.items.length > 0 ? (
              <Button asChild variant="ghost" size="sm">
                <Link to="/candidate/interviews">
                  View all
                  <ArrowRight />
                </Link>
              </Button>
            ) : undefined
          }
        >
          {upcomingInterviews.length === 0 ? (
            <DashboardEmptyState
              icon={CalendarClock}
              title="No upcoming interviews"
              description="Scheduled interviews with hiring teams will show up here."
            />
          ) : (
            <ul className="flex flex-col divide-y divide-border">
              {upcomingInterviews.slice(0, 4).map((interview) => (
                <li key={interview.id} className="py-3 first:pt-0 last:pb-0">
                  <Link
                    to={`/candidate/interviews/${interview.id}`}
                    className="flex items-start justify-between gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-foreground">
                        {interview.title} · {interview.jobTitle}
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
      </div>

      <DashboardSection
        title="Recommended for you"
        description="Open roles matched to the skills on your profile."
        action={
          recommendations.items.length > 0 ? (
            <Button asChild variant="ghost" size="sm">
              <Link to="/candidate/recommendations">
                See all
                <ArrowRight />
              </Link>
            </Button>
          ) : undefined
        }
      >
        {recommendations.items.length === 0 ? (
          <DashboardEmptyState
            icon={Sparkles}
            title="No recommendations yet"
            description="Add skills to your profile so we can match you to suitable open roles."
            action={
              <Button asChild variant="outline" size="sm">
                <Link to="/candidate/profile">Add skills</Link>
              </Button>
            }
          />
        ) : (
          <ul className="grid gap-3 sm:grid-cols-2">
            {recommendations.items.map((job) => (
              <li key={job.jobPostingId}>
                <Link
                  to={`/jobs/${job.jobPostingId}/match`}
                  className="flex h-full flex-col gap-2 rounded-lg border border-border p-4 transition-colors hover:border-primary/40 hover:bg-accent/40 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                >
                  <div className="flex items-start justify-between gap-2">
                    <p className="min-w-0 text-sm font-semibold text-foreground text-pretty">
                      {job.jobTitle}
                    </p>
                    <StatusBadge tone="info" withDot={false}>
                      {Math.round(job.score)}% match
                    </StatusBadge>
                  </div>
                  <p className="text-xs text-muted-foreground">
                    {job.organizationName} · {job.departmentName}
                  </p>
                  <p className="text-xs text-muted-foreground">
                    {Math.round(job.requiredSkillCoveragePercentage)}% of required skills ·{' '}
                    {job.missingRequiredSkills.length === 0
                      ? 'all required skills met'
                      : `${job.missingRequiredSkills.length} to develop`}
                  </p>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </DashboardSection>

      {profile && topSkills.length > 0 ? (
        <DashboardSection
          title="Your skills"
          description="The skills recruiters and matching use to assess your fit."
          action={
            <Button asChild variant="outline" size="sm">
              <Link to="/candidate/profile">Manage skills</Link>
            </Button>
          }
        >
          <div className="flex flex-col gap-4">
            <ul className="flex flex-wrap gap-2">
              {topSkills.map((skill) => (
                <li key={skill.skillId}>
                  <Badge variant="secondary" className="font-medium">
                    {skill.skillName}
                    <span className="ml-1 text-muted-foreground">· {skill.proficiencyLevel}</span>
                  </Badge>
                </li>
              ))}
            </ul>
            <dl className="flex flex-wrap gap-x-8 gap-y-2 text-sm">
              <div className="flex items-center gap-2">
                <MapPin className="size-4 text-muted-foreground" aria-hidden="true" />
                <dt className="sr-only">Location</dt>
                <dd className="text-foreground">{profile.location || 'Location not set'}</dd>
              </div>
              <div className="flex items-center gap-2">
                <GraduationCap className="size-4 text-muted-foreground" aria-hidden="true" />
                <dt className="sr-only">Education</dt>
                <dd className="text-foreground">{profile.educationLevel}</dd>
              </div>
              <div className="flex items-center gap-2">
                <ClipboardList className="size-4 text-muted-foreground" aria-hidden="true" />
                <dt className="sr-only">Experience</dt>
                <dd className="text-foreground">
                  {profile.yearsOfExperience} year{profile.yearsOfExperience === 1 ? '' : 's'}{' '}
                  experience
                </dd>
              </div>
            </dl>
          </div>
        </DashboardSection>
      ) : null}

      <DashboardSection title="Quick actions" description="Jump straight to what you need.">
        <DashboardQuickActions actions={quickActions} />
      </DashboardSection>
    </main>
  );
}
