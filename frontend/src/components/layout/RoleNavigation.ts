import {
  LayoutDashboard,
  Search,
  User,
  FileText,
  Sparkles,
  CalendarDays,
  Briefcase,
  BarChart3,
  Users,
  ScrollText,
  type LucideIcon,
} from 'lucide-react';

/** The four application roles, matching the backend role names exactly. */
export type AppRole = 'Candidate' | 'Recruiter' | 'HiringManager' | 'Administrator';

export interface NavItem {
  title: string;
  url: string;
  icon: LucideIcon;
  /** When true, the item is active for any route beginning with `url`. */
  matchPrefix?: boolean;
}

export interface NavGroup {
  /** Group heading; empty string renders an unlabelled group. */
  label: string;
  items: NavItem[];
}

export const ROLE_LABELS: Record<AppRole, string> = {
  Candidate: 'Candidate',
  Recruiter: 'Recruiter',
  HiringManager: 'Hiring Manager',
  Administrator: 'Administrator',
};

/** Highest-privilege role first — used to pick the primary role for a user. */
const ROLE_PRIORITY: readonly AppRole[] = ['Administrator', 'Recruiter', 'HiringManager', 'Candidate'];

/** Narrow arbitrary role strings from the API to the known application roles. */
export function knownRoles(roles: readonly string[]): AppRole[] {
  return ROLE_PRIORITY.filter((role) => roles.includes(role));
}

/** The single role that drives the default dashboard and the current-role label. */
export function primaryRole(roles: readonly string[]): AppRole | null {
  return ROLE_PRIORITY.find((role) => roles.includes(role)) ?? null;
}

/**
 * Navigation groups for the roles a user actually holds. Every URL is a real,
 * top-level route from App.tsx; per-record routes (a specific job's applicants,
 * an interview's evaluation, etc.) are reached from within those pages, so they
 * are deliberately not surfaced as standalone nav links.
 */
export function navGroupsForRoles(roles: readonly string[]): NavGroup[] {
  const held = new Set(knownRoles(roles));
  const groups: NavGroup[] = [];

  // Shared, always-available destinations for any authenticated user.
  const overview: NavItem[] = [
    { title: 'Dashboard', url: '/dashboard', icon: LayoutDashboard },
    { title: 'Browse jobs', url: '/jobs', icon: Search, matchPrefix: true },
  ];
  groups.push({ label: '', items: overview });

  if (held.has('Candidate')) {
    groups.push({
      label: 'Candidate',
      items: [
        { title: 'Profile & skills', url: '/candidate/profile', icon: User },
        { title: 'Applications', url: '/candidate/applications', icon: FileText, matchPrefix: true },
        { title: 'Recommendations', url: '/candidate/recommendations', icon: Sparkles },
        { title: 'Interviews', url: '/candidate/interviews', icon: CalendarDays, matchPrefix: true },
      ],
    });
  }

  if (held.has('Recruiter')) {
    groups.push({
      label: 'Recruiter',
      items: [
        { title: 'My jobs', url: '/recruiter/jobs', icon: Briefcase, matchPrefix: true },
        { title: 'Analytics', url: '/recruiter/analytics', icon: BarChart3, matchPrefix: true },
      ],
    });
  }

  if (held.has('HiringManager')) {
    groups.push({
      label: 'Hiring Manager',
      items: [
        {
          title: 'Assigned interviews',
          url: '/hiring-manager/interviews',
          icon: CalendarDays,
          matchPrefix: true,
        },
      ],
    });
  }

  if (held.has('Administrator')) {
    groups.push({
      label: 'Administrator',
      items: [
        { title: 'Users', url: '/admin/users', icon: Users, matchPrefix: true },
        { title: 'Platform analytics', url: '/admin/analytics', icon: BarChart3 },
        { title: 'Audit logs', url: '/admin/audit-logs', icon: ScrollText },
      ],
    });
  }

  return groups;
}

/** True when `pathname` should mark `item` as the active route. */
export function isNavItemActive(item: NavItem, pathname: string): boolean {
  if (item.matchPrefix) {
    return pathname === item.url || pathname.startsWith(`${item.url}/`);
  }
  return pathname === item.url;
}
