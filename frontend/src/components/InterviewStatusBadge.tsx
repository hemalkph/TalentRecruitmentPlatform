import { INTERVIEW_STATUS_LABELS } from '../types/interview';
import type { InterviewStatus } from '../types/interview';

/**
 * Renders an interview status as a labelled badge. Status is conveyed by text (not
 * colour alone) so it remains accessible.
 */
export function InterviewStatusBadge({ status }: { status: InterviewStatus }) {
  return (
    <span className={`interview-badge interview-badge--${status.toLowerCase()}`}>
      {INTERVIEW_STATUS_LABELS[status]}
    </span>
  );
}
