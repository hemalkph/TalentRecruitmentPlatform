import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { administrationService } from '../services/administrationService';
import { ApiError } from '../services/apiClient';
import { UserStatusBadge } from '../components/UserStatusBadge';
import { MANAGEABLE_ROLES, roleLabel } from '../types/administration';
import type { AdminUserListItem } from '../types/administration';
import { formatDate } from '../utils/jobFormat';

const PAGE_SIZE = 20;

export function AdminUsersPage() {
  const [users, setUsers] = useState<AdminUserListItem[]>([]);
  const [total, setTotal] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // Committed filters (applied on submit) vs. the live input values.
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [role, setRole] = useState('');
  const [activeFilter, setActiveFilter] = useState<'all' | 'active' | 'inactive'>('all');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await administrationService.getUsers({
        search: search || undefined,
        role: role || undefined,
        isActive: activeFilter === 'all' ? undefined : activeFilter === 'active',
        page,
        pageSize: PAGE_SIZE,
      });
      setUsers(result.items);
      setTotal(result.totalCount);
      setTotalPages(Math.max(1, result.totalPages));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load users.');
    } finally {
      setLoading(false);
    }
  }, [search, role, activeFilter, page]);

  useEffect(() => { void load(); }, [load]);

  const applyFilters = (event: React.FormEvent) => {
    event.preventDefault();
    setPage(1);
    setSearch(searchInput.trim());
  };

  return (
    <main className="candidate-page">
      <div className="candidate-container candidate-container--wide">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">User management</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">Back to dashboard</Link>
        </header>

        <section className="candidate-card">
          <form className="admin-filters" onSubmit={applyFilters}>
            <label className="auth-field" htmlFor="user-search">
              <span>Search by name or email</span>
              <input
                id="user-search"
                type="search"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
                placeholder="e.g. jordan or jordan@example.com"
              />
            </label>
            <label className="auth-field" htmlFor="user-role">
              <span>Role</span>
              <select id="user-role" value={role} onChange={(e) => { setRole(e.target.value); setPage(1); }}>
                <option value="">All roles</option>
                {MANAGEABLE_ROLES.map((r) => (
                  <option key={r} value={r}>{roleLabel(r)}</option>
                ))}
              </select>
            </label>
            <label className="auth-field" htmlFor="user-status">
              <span>Status</span>
              <select
                id="user-status"
                value={activeFilter}
                onChange={(e) => { setActiveFilter(e.target.value as 'all' | 'active' | 'inactive'); setPage(1); }}
              >
                <option value="all">All</option>
                <option value="active">Active</option>
                <option value="inactive">Deactivated</option>
              </select>
            </label>
            <button type="submit" className="auth-button">Search</button>
          </form>
        </section>

        {loading ? (
          <p className="auth-status-screen">Loading users…</p>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : users.length === 0 ? (
          <section className="candidate-card">
            <p className="candidate-empty">No users match the current filters.</p>
          </section>
        ) : (
          <>
            <p className="admin-result-count">{total} user{total === 1 ? '' : 's'} found</p>
            <div className="admin-table-wrapper" role="region" aria-label="Users">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th scope="col">Name</th>
                    <th scope="col">Email</th>
                    <th scope="col">Roles</th>
                    <th scope="col">Status</th>
                    <th scope="col">Joined</th>
                    <th scope="col"><span className="sr-only">Actions</span></th>
                  </tr>
                </thead>
                <tbody>
                  {users.map((u) => (
                    <tr key={u.userId}>
                      <td data-label="Name">{u.fullName}</td>
                      <td data-label="Email">{u.email}</td>
                      <td data-label="Roles">{u.roles.map(roleLabel).join(', ') || '—'}</td>
                      <td data-label="Status"><UserStatusBadge isActive={u.isActive} /></td>
                      <td data-label="Joined">{formatDate(u.createdAtUtc)}</td>
                      <td data-label="Actions">
                        <Link className="auth-button auth-button--ghost" to={`/admin/users/${u.userId}`}>
                          Manage
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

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
