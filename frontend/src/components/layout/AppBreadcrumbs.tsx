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

interface Crumb {
  label: string;
  to?: string;
}

/** Friendly labels for known path segments. */
const SEGMENT_LABEL: Record<string, string> = {
  dashboard: 'Dashboard',
  jobs: 'Jobs',
  candidate: 'Candidate',
  recruiter: 'Recruiter',
  'hiring-manager': 'Hiring Manager',
  admin: 'Administration',
  profile: 'Profile & skills',
  applications: 'Applications',
  recommendations: 'Recommended jobs',
  interviews: 'Interviews',
  analytics: 'Analytics',
  users: 'Users',
  'audit-logs': 'Audit logs',
  'ranked-applications': 'Candidate ranking',
  new: 'New',
  edit: 'Edit',
  evaluate: 'Evaluate',
  apply: 'Apply',
  match: 'Job match',
};

/** Cumulative paths that map to a real, linkable listing route in App.tsx. */
const LINKABLE_PATHS = new Set<string>([
  '/dashboard',
  '/jobs',
  '/candidate/profile',
  '/candidate/applications',
  '/candidate/recommendations',
  '/candidate/interviews',
  '/recruiter/jobs',
  '/recruiter/analytics',
  '/hiring-manager/interviews',
  '/admin/users',
  '/admin/analytics',
  '/admin/audit-logs',
]);

/** Route params (uuids, numeric ids) collapse to a generic "Details" crumb. */
function isIdSegment(segment: string): boolean {
  return /^[0-9]+$/.test(segment) || /[0-9a-f]{8}-[0-9a-f]{4}/i.test(segment) || segment.length >= 20;
}

function titleCase(segment: string): string {
  return segment.replace(/-/g, ' ').replace(/\b\w/g, (c) => c.toUpperCase());
}

function buildCrumbs(pathname: string): Crumb[] {
  const segments = pathname.split('/').filter(Boolean);
  const crumbs: Crumb[] = [];

  if (pathname !== '/dashboard') {
    crumbs.push({ label: 'Dashboard', to: '/dashboard' });
  }

  let cumulative = '';
  segments.forEach((segment) => {
    cumulative += `/${segment}`;
    const label = isIdSegment(segment)
      ? 'Details'
      : (SEGMENT_LABEL[segment] ?? titleCase(segment));
    crumbs.push({ label, to: LINKABLE_PATHS.has(cumulative) ? cumulative : undefined });
  });

  return crumbs;
}

/** Route-derived breadcrumb trail shown in the app header. */
export function AppBreadcrumbs() {
  const { pathname } = useLocation();
  const crumbs = buildCrumbs(pathname);
  const lastIndex = crumbs.length - 1;

  return (
    <Breadcrumb>
      <BreadcrumbList>
        {crumbs.map((crumb, index) => {
          const isLast = index === lastIndex;
          return (
            <Fragment key={`${crumb.label}-${index}`}>
              <BreadcrumbItem>
                {isLast || !crumb.to ? (
                  <BreadcrumbPage>{crumb.label}</BreadcrumbPage>
                ) : (
                  <BreadcrumbLink asChild>
                    <Link to={crumb.to}>{crumb.label}</Link>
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
