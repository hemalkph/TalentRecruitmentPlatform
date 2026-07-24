import { Outlet } from 'react-router-dom';
import { AppShell } from './AppShell';

/**
 * Route layout element that renders every nested authenticated page inside the
 * shared portal shell. Used as a parent route so all protected and role-guarded
 * pages share the same sidebar, header and breadcrumbs.
 */
export function AppShellLayout() {
  return (
    <AppShell>
      <Outlet />
    </AppShell>
  );
}
