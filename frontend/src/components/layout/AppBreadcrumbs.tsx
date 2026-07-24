import { Fragment } from 'react';
import { Link, useLocation } from 'react-router-dom';
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from '@/components/ui/breadcrumb';

/** Human labels for known path segments; anything else is title-cased. */
const SEGMENT_LABELS: Record<string, string> = {
  dashboard: 'Dashboard',
  jobs: 'Jobs',
  candidate: 'Candidate',
  recruiter: 'Recruiter',
  'hiring-manager': 'Hiring Manager',
  admin: 'Administration',
  profile: 'Profile',
  applications: 'Applications',
  recommendations: 'Recommendations',
  interviews: 'Interviews',
  analytics: 'Analytics',
  users: 'Users',
  'audit-logs': 'Audit logs',
  'ranked-applications': 'Candidate ranking',
  match: 'Match',
  apply: 'Apply',
  new: 'New',
  edit: 'Edit',
  evaluate: 'Evaluate',
};

function labelFor(segment: string): string {
  if (SEGMENT_LABELS[segment]) return SEGMENT_LABELS[segment];
  // Route params (ids) are opaque; show a short, non-sensitive placeholder.
  if (/^[0-9a-f-]{8,}$/i.test(segment)) return 'Details';
  return segment.charAt(0).toUpperCase() + segment.slice(1);
}

interface Crumb {
  label: string;
  href: string;
}

/**
 * Breadcrumb trail derived from the current path. The first crumb always links
 * back to the dashboard so every authenticated page has a way home.
 */
export function AppBreadcrumbs() {
  const { pathname } = useLocation();
  const segments = pathname.split('/').filter(Boolean);

  const crumbs: Crumb[] = [];
  let href = '';
  for (const segment of segments) {
    href += `/${segment}`;
    crumbs.push({ label: labelFor(segment), href });
  }

  if (crumbs.length === 0) {
    crumbs.push({ label: 'Dashboard', href: '/dashboard' });
  }

  return (
    <Breadcrumb>
      <BreadcrumbList>
        {crumbs.map((crumb, index) => {
          const isLast = index === crumbs.length - 1;
          return (
            <Fragment key={crumb.href}>
              <BreadcrumbItem>
                {isLast ? (
                  <BreadcrumbPage>{crumb.label}</BreadcrumbPage>
                ) : (
                  <BreadcrumbLink asChild>
                    <Link to={crumb.href}>{crumb.label}</Link>
                  </BreadcrumbLink>
                )}
              </BreadcrumbItem>
              {!isLast && <BreadcrumbSeparator />}
            </Fragment>
          );
        })}
      </BreadcrumbList>
    </Breadcrumb>
  );
}
