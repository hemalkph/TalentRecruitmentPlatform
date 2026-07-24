import type { ReactNode } from 'react';
import { cva } from 'class-variance-authority';
import type { VariantProps } from 'class-variance-authority';
import { cn } from '@/lib/utils';
import type { ApplicationStatus } from '@/types/application';
import { APPLICATION_STATUS_LABELS } from '@/types/application';
import type { InterviewStatus } from '@/types/interview';
import { INTERVIEW_STATUS_LABELS } from '@/types/interview';
import type { JobStatus } from '@/types/job';

/**
 * A single status pill used across all dashboards. The status word is always
 * shown as text, so meaning never depends on colour alone (accessibility). The
 * tone colours are the exact semantic values the original badges used.
 */
const statusBadgeVariants = cva(
  'inline-flex items-center gap-1.5 rounded-full border px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap',
  {
    variants: {
      tone: {
        success: 'bg-success/10 text-success-foreground border-success/30',
        warning: 'bg-warning/10 text-warning-foreground border-warning/30',
        danger: 'bg-danger/10 text-danger-foreground border-danger/30',
        info: 'bg-info/10 text-info-foreground border-info/30',
        purple: 'bg-purple/10 text-purple-foreground border-purple/30',
        teal: 'bg-teal/10 text-teal-foreground border-teal/30',
        neutral: 'bg-neutral/10 text-neutral-foreground border-neutral/30',
      },
    },
    defaultVariants: { tone: 'neutral' },
  },
);

export type StatusTone = NonNullable<VariantProps<typeof statusBadgeVariants>['tone']>;

interface StatusBadgeProps {
  tone: StatusTone;
  children: ReactNode;
  /** Show the leading dot (decorative; text remains the source of truth). */
  withDot?: boolean;
  className?: string;
}

export function StatusBadge({ tone, children, withDot = true, className }: StatusBadgeProps) {
  return (
    <span className={cn(statusBadgeVariants({ tone }), className)}>
      {withDot ? (
        <span className="size-1.5 rounded-full bg-current" aria-hidden="true" />
      ) : null}
      {children}
    </span>
  );
}

/* ---- Tone resolvers: keep status→colour mapping in one place ---- */

export function applicationTone(status: ApplicationStatus): StatusTone {
  switch (status) {
    case 'Submitted':
      return 'info';
    case 'UnderReview':
      return 'warning';
    case 'Shortlisted':
      return 'purple';
    case 'InterviewScheduled':
      return 'teal';
    case 'Selected':
      return 'success';
    case 'Rejected':
      return 'danger';
    case 'Withdrawn':
      return 'neutral';
  }
}

export function interviewTone(status: InterviewStatus): StatusTone {
  switch (status) {
    case 'Scheduled':
      return 'info';
    case 'Completed':
      return 'success';
    case 'Cancelled':
      return 'neutral';
  }
}

export function jobTone(status: JobStatus): StatusTone {
  switch (status) {
    case 'Draft':
      return 'neutral';
    case 'Published':
      return 'success';
    case 'Closed':
      return 'warning';
    case 'Archived':
      return 'neutral';
  }
}

/** Convenience wrappers for the common domains. */
export function ApplicationStatusBadge({ status }: { status: ApplicationStatus }) {
  return <StatusBadge tone={applicationTone(status)}>{APPLICATION_STATUS_LABELS[status]}</StatusBadge>;
}

export function InterviewStatusBadge({ status }: { status: InterviewStatus }) {
  return <StatusBadge tone={interviewTone(status)}>{INTERVIEW_STATUS_LABELS[status]}</StatusBadge>;
}
