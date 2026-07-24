import type { HiringFunnel } from '../types/analytics';

/**
 * Displays the current-status hiring funnel. These are counts of each application's
 * CURRENT status — not a historical conversion time-series — and the caption says so.
 */
export function HiringFunnelDisplay({ funnel }: { funnel: HiringFunnel }) {
  const stages: { label: string; value: number }[] = [
    { label: 'Submitted', value: funnel.submitted },
    { label: 'Under review', value: funnel.underReview },
    { label: 'Shortlisted', value: funnel.shortlisted },
    { label: 'Interview scheduled', value: funnel.interviewScheduled },
    { label: 'Selected', value: funnel.selected },
    { label: 'Rejected', value: funnel.rejected },
    { label: 'Withdrawn', value: funnel.withdrawn },
  ];
  const max = stages.reduce((m, s) => Math.max(m, s.value), 0);

  return (
    <div className="funnel">
      <ul className="funnel__list">
        {stages.map((stage) => (
          <li key={stage.label} className="funnel__row">
            <span className="funnel__label">{stage.label}</span>
            <span className="funnel__bar" aria-hidden="true">
              <span
                className="funnel__bar-fill"
                style={{ width: max > 0 ? `${(stage.value / max) * 100}%` : '0%' }}
              />
            </span>
            <span className="funnel__count">{stage.value}</span>
          </li>
        ))}
      </ul>
      <p className="funnel__basis">{funnel.basis}</p>
    </div>
  );
}
