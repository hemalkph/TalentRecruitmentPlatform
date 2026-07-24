import type { ReactNode } from 'react';

/** A single labelled metric tile for the analytics dashboards. */
export function AnalyticsMetricCard({
  label,
  value,
  hint,
}: {
  label: string;
  value: ReactNode;
  hint?: string;
}) {
  return (
    <div className="metric-card">
      <p className="metric-card__value">{value}</p>
      <p className="metric-card__label">{label}</p>
      {hint && <p className="metric-card__hint">{hint}</p>}
    </div>
  );
}

/**
 * Renders a list of status/count pairs as an accessible breakdown. Counts are shown
 * as text; a proportional bar is decorative only (aria-hidden).
 */
export function StatusCountList({
  title,
  counts,
}: {
  title: string;
  counts: { status: string; count: number }[];
}) {
  const max = counts.reduce((m, c) => Math.max(m, c.count), 0);
  return (
    <div className="status-breakdown">
      <h3 className="status-breakdown__title">{title}</h3>
      {counts.length === 0 ? (
        <p className="candidate-empty">No data available.</p>
      ) : (
        <ul className="status-breakdown__list">
          {counts.map((c) => (
            <li key={c.status} className="status-breakdown__row">
              <span className="status-breakdown__label">{c.status}</span>
              <span className="status-breakdown__bar" aria-hidden="true">
                <span
                  className="status-breakdown__bar-fill"
                  style={{ width: max > 0 ? `${(c.count / max) * 100}%` : '0%' }}
                />
              </span>
              <span className="status-breakdown__count">{c.count}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
