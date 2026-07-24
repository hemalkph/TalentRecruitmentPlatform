import { auditActionLabel } from '../types/audit';
import type { AuditLog } from '../types/audit';
import { formatDateTime } from '../utils/jobFormat';

/**
 * Formats the small, safe metadata JSON as readable key/value text. The backend only
 * stores non-sensitive descriptors here (previous/new status, role, round number),
 * so it is safe to render; anything unparseable is shown verbatim as a fallback.
 */
function formatMetadata(metadataJson: string | null): { key: string; value: string }[] | string | null {
  if (!metadataJson) return null;
  try {
    const parsed = JSON.parse(metadataJson) as Record<string, unknown>;
    if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
      return Object.entries(parsed).map(([key, value]) => ({ key, value: String(value) }));
    }
  } catch {
    // Fall through: render the raw string.
  }
  return metadataJson;
}

function MetadataCell({ metadataJson }: { metadataJson: string | null }) {
  const formatted = formatMetadata(metadataJson);
  if (formatted === null) return <span className="audit-meta audit-meta--empty">—</span>;
  if (typeof formatted === 'string') return <span className="audit-meta">{formatted}</span>;
  return (
    <ul className="audit-meta__list">
      {formatted.map((entry) => (
        <li key={entry.key}>
          <span className="audit-meta__key">{entry.key}:</span> {entry.value}
        </li>
      ))}
    </ul>
  );
}

/**
 * Renders audit records newest-first as a responsive table (desktop) / cards (mobile,
 * via CSS). Read-only by design: there are deliberately NO edit or delete controls.
 */
export function AuditLogTable({ logs }: { logs: AuditLog[] }) {
  return (
    <div className="audit-table-wrapper" role="region" aria-label="Audit log entries">
      <table className="audit-table">
        <thead>
          <tr>
            <th scope="col">When</th>
            <th scope="col">Actor</th>
            <th scope="col">Action</th>
            <th scope="col">Entity</th>
            <th scope="col">Description</th>
            <th scope="col">Details</th>
          </tr>
        </thead>
        <tbody>
          {logs.map((log) => (
            <tr key={log.id}>
              <td data-label="When">{formatDateTime(log.createdAtUtc)}</td>
              <td data-label="Actor">
                {log.actorName || 'System'}
                {log.actorEmail && <span className="audit-table__email">{log.actorEmail}</span>}
              </td>
              <td data-label="Action">
                <span className="audit-action">{auditActionLabel(log.action)}</span>
              </td>
              <td data-label="Entity">
                {log.entityType}
                {log.entityId && <span className="audit-table__id" title={log.entityId}>#{log.entityId.slice(0, 8)}</span>}
              </td>
              <td data-label="Description">{log.description}</td>
              <td data-label="Details"><MetadataCell metadataJson={log.metadataJson} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
