import { APPLICATION_STATUS_LABELS } from '../types/application';
import type { ApplicationStatusHistory } from '../types/application';
import { formatDateTime } from '../utils/jobFormat';

interface Props {
  history: ApplicationStatusHistory[];
}

/**
 * Chronological, read-only status-history timeline. Each entry shows the previous
 * and new status, an optional note, and the change time. Internal user ids are
 * never rendered.
 */
export function ApplicationStatusTimeline({ history }: Props) {
  if (history.length === 0) {
    return <p className="candidate-empty">No status history yet.</p>;
  }

  return (
    <ol className="app-timeline">
      {history.map((entry) => (
        <li key={entry.id} className="app-timeline__item">
          <span className={`app-badge app-badge--${entry.toStatus.toLowerCase()}`}>
            {APPLICATION_STATUS_LABELS[entry.toStatus]}
          </span>
          <div className="app-timeline__body">
            <p className="app-timeline__transition">
              {entry.fromStatus
                ? `${APPLICATION_STATUS_LABELS[entry.fromStatus]} → ${APPLICATION_STATUS_LABELS[entry.toStatus]}`
                : `Application ${APPLICATION_STATUS_LABELS[entry.toStatus].toLowerCase()}`}
            </p>
            {entry.note && <p className="app-timeline__note">{entry.note}</p>}
            <p className="app-timeline__date">{formatDateTime(entry.changedAtUtc)}</p>
          </div>
        </li>
      ))}
    </ol>
  );
}
