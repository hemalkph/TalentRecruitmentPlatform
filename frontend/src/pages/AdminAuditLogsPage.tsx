import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { auditService } from '../services/auditService';
import { ApiError } from '../services/apiClient';
import { AuditLogTable } from '../components/AuditLogTable';
import { AUDIT_ACTION_LABELS, AUDIT_ENTITY_TYPES, auditActionLabel } from '../types/audit';
import type { AuditLog, AuditLogSearchFilters } from '../types/audit';

const PAGE_SIZE = 20;
const KNOWN_ACTIONS = Object.keys(AUDIT_ACTION_LABELS);

export function AdminAuditLogsPage() {
  const [logs, setLogs] = useState<AuditLog[]>([]);
  const [total, setTotal] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [action, setAction] = useState('');
  const [entityType, setEntityType] = useState('');
  const [entityId, setEntityId] = useState('');
  const [actorUserId, setActorUserId] = useState('');
  const [fromInput, setFromInput] = useState('');
  const [toInput, setToInput] = useState('');
  const [applied, setApplied] = useState<AuditLogSearchFilters>({});

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await auditService.searchAuditLogs({ ...applied, page, pageSize: PAGE_SIZE });
      setLogs(result.items);
      setTotal(result.totalCount);
      setTotalPages(Math.max(1, result.totalPages));
    } catch (err) {
      if (err instanceof ApiError && err.status === 400) {
        setError('Please check the filters — the date range or an id may be invalid.');
      } else {
        setError(err instanceof ApiError ? err.message : 'Failed to load audit logs.');
      }
    } finally {
      setLoading(false);
    }
  }, [applied, page]);

  useEffect(() => { void load(); }, [load]);

  const applyFilters = (event: React.FormEvent) => {
    event.preventDefault();
    setPage(1);
    setApplied({
      action: action || undefined,
      entityType: entityType || undefined,
      entityId: entityId.trim() || undefined,
      actorUserId: actorUserId.trim() || undefined,
      fromUtc: fromInput ? `${fromInput}T00:00:00.000Z` : undefined,
      toUtc: toInput ? `${toInput}T23:59:59.999Z` : undefined,
    });
  };

  const clearFilters = () => {
    setAction('');
    setEntityType('');
    setEntityId('');
    setActorUserId('');
    setFromInput('');
    setToInput('');
    setPage(1);
    setApplied({});
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container candidate-container--wide">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Audit logs</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
        </header>

        <section className="candidate-card">
          <form className="admin-filters" onSubmit={applyFilters}>
            <label className="auth-field" htmlFor="audit-action">
              <span>Action</span>
              <select id="audit-action" value={action} onChange={(e) => setAction(e.target.value)}>
                <option value="">All actions</option>
                {KNOWN_ACTIONS.map((a) => (
                  <option key={a} value={a}>{auditActionLabel(a)}</option>
                ))}
              </select>
            </label>
            <label className="auth-field" htmlFor="audit-entity">
              <span>Entity type</span>
              <select id="audit-entity" value={entityType} onChange={(e) => setEntityType(e.target.value)}>
                <option value="">All entities</option>
                {AUDIT_ENTITY_TYPES.map((t) => (
                  <option key={t} value={t}>{t}</option>
                ))}
              </select>
            </label>
            <label className="auth-field" htmlFor="audit-entity-id">
              <span>Entity ID (optional)</span>
              <input id="audit-entity-id" type="text" value={entityId} onChange={(e) => setEntityId(e.target.value)} placeholder="GUID" />
            </label>
            <label className="auth-field" htmlFor="audit-actor-id">
              <span>Actor user ID (optional)</span>
              <input id="audit-actor-id" type="text" value={actorUserId} onChange={(e) => setActorUserId(e.target.value)} placeholder="GUID" />
            </label>
            <label className="auth-field" htmlFor="audit-from">
              <span>From (UTC)</span>
              <input id="audit-from" type="date" value={fromInput} onChange={(e) => setFromInput(e.target.value)} />
            </label>
            <label className="auth-field" htmlFor="audit-to">
              <span>To (UTC)</span>
              <input id="audit-to" type="date" value={toInput} onChange={(e) => setToInput(e.target.value)} />
            </label>
            <div className="admin-filters__actions">
              <button type="submit" className="auth-button">Apply filters</button>
              <button type="button" className="auth-button auth-button--ghost" onClick={clearFilters}>Clear</button>
            </div>
          </form>
          <p className="candidate-empty">
            The audit trail is append-only: entries are recorded automatically and cannot be edited or
            deleted. Newest entries appear first.
          </p>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading audit logs…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : logs.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">No audit entries match the current filters.</p>
          </section>
        ) : (
          <>
            <p className="admin-result-count">{total} entr{total === 1 ? 'y' : 'ies'} found</p>
            <AuditLogTable logs={logs} />
            {totalPages > 1 && (
              <nav className="pagination" aria-label="Pagination">
                <button
                  type="button"
                  className="auth-button auth-button--ghost"
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={page <= 1}
                >
                  Previous
                </button>
                <span className="pagination__status">Page {page} of {totalPages}</span>
                <button
                  type="button"
                  className="auth-button auth-button--ghost"
                  onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                  disabled={page >= totalPages}
                >
                  Next
                </button>
              </nav>
            )}
          </>
        )}
      </div>
    </main>
  );
}
