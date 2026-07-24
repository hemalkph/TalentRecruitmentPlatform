import { Badge } from '@/components/ui/badge';
import { cn } from '@/lib/utils';
import { APPLICATION_STATUS_LABELS, type ApplicationStatus } from '@/types/application';
import { INTERVIEW_STATUS_LABELS, type InterviewStatus } from '@/types/interview';
import type { JobStatus } from '@/types/job';

export type StatusTone = 'success' | 'info' | 'warning' | 'destructive' | 'neutral';

/**
 * Status tones reuse the platform's existing status colours (green success, blue
 * in-progress, amber attention, red rejection, slate neutral). The text label is
 * always shown, so status is never communicated by colour alone.
 */
const TONE_CLASS: Record<StatusTone, string> = {
  success: 'border-transparent bg-[#dcfce7] text-[#15803d]',
  info: 'border-transparent bg-[#dbeafe] text-[#1d4ed8]',
  warning: 'border-transparent bg-[#fef3c7] text-[#b45309]',
  destructive: 'border-transparent bg-[#fee2e2] text-[#b91c1c]',
  neutral: 'border-transparent bg-secondary text-secondary-foreground',
};

const APPLICATION_TONE: Record<ApplicationStatus, StatusTone> = {
  Submitted: 'neutral',
  UnderReview: 'info',
  Shortlisted: 'info',
  InterviewScheduled: 'info',
  Selected: 'success',
  Rejected: 'destructive',
  Withdrawn: 'neutral',
};

const INTERVIEW_TONE: Record<InterviewStatus, StatusTone> = {
  Scheduled: 'info',
  Completed: 'success',
  Cancelled: 'neutral',
};

const JOB_TONE: Record<JobStatus, StatusTone> = {
  Draft: 'neutral',
  Published: 'success',
  Closed: 'warning',
  Archived: 'neutral',
};

const JOB_STATUS_LABELS: Record<JobStatus, string> = {
  Draft: 'Draft',
  Published: 'Published',
  Closed: 'Closed',
  Archived: 'Archived',
};

export function StatusBadge({
  tone,
  label,
  className,
}: {
  tone: StatusTone;
  label: string;
  className?: string;
}) {
  return <Badge className={cn('font-medium', TONE_CLASS[tone], className)}>{label}</Badge>;
}

export function ApplicationStatusBadge({ status }: { status: ApplicationStatus }) {
  return <StatusBadge tone={APPLICATION_TONE[status]} label={APPLICATION_STATUS_LABELS[status]} />;
}

export function InterviewStatusBadge({ status }: { status: InterviewStatus }) {
  return <StatusBadge tone={INTERVIEW_TONE[status]} label={INTERVIEW_STATUS_LABELS[status]} />;
}

export function JobStatusBadge({ status }: { status: JobStatus }) {
  return <StatusBadge tone={JOB_TONE[status]} label={JOB_STATUS_LABELS[status]} />;
}
