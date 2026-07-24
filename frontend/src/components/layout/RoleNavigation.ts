import type { LucideIcon } from 'lucide-react';
import {
  LayoutDashboard,
  User,
  Briefcase,
  Sparkles,
  FileText,
  CalendarClock,
  BarChart3,
  Users,
  ScrollText,
} from 'lucide-react';
import { roleLabel } from '@/types/administration';

/**
 * Typed navigation model for the authenticated shell. Every `url` below is a real
 * route declared in App.tsx — no invented or per-parameter (":id") destinations,
 * so the sidebar never renders a dead link. Per-job / per-interview screens are
 * reached contextually from their parent list, not from global navigation.
 */
export interface NavItem {
  title: string;
  url: string;
  icon: LucideIcon;
  /** Match the route exactly (no descendant highlighting) — used for index-like links. */
  end?: boolean;
}

/** The four application roles, most-privileged first (used to pick a primary role). */
export const ROLE_PRIORITY = ['Administrator', 'Recruiter', 'HiringManager', 'Candidate'] as const;
export type AppRole = (typeof ROLE_PRIORITY)[number];

const DASHBOARD_ITEM: NavItem = { title: 'Dashboard', url: '/dashboard', icon: LayoutDashboard, end: true };
const BROWSE_JOBS_ITEM: NavItem = { title: 'Browse jobs', url: '/jobs', icon: Briefcase };

/** Navigation per role — only routes that exist and are reachable for that role. */
const ROLE_NAVIGATION: Record<AppRole, NavItem[]> = {
  Candidate: [
    DASHBOARD_ITEM,
    { title: 'Recommended jobs', url: '/candidate/recommendations', icon: Sparkles },
    BROWSE_JOBS_ITEM,
    { title: 'My applications', url: '/candidate/applications', icon: FileText },
    { title: 'My interviews', url: '/candidate/interviews', icon: CalendarClock },
    { title: 'Profile & skills', url: '/candidate/profile', icon: User },
  ],
  Recruiter: [
    DASHBOARD_ITEM,
    { title: 'My jobs', url: '/recruiter/jobs', icon: Briefcase },
    { title: 'Analytics', url: '/recruiter/analytics', icon: BarChart3 },
    BROWSE_JOBS_ITEM,
  ],
  HiringManager: [
    DASHBOARD_ITEM,
    { title: 'Assigned interviews', url: '/hiring-manager/interviews', icon: CalendarClock },
    BROWSE_JOBS_ITEM,
  ],
  Administrator: [
    DASHBOARD_ITEM,
    { title: 'Users', url: '/admin/users', icon: Users },
    { title: 'Platform analytics', url: '/admin/analytics', icon: BarChart3 },
    { title: 'Audit logs', url: '/admin/audit-logs', icon: ScrollText },
  ],
};

/** Returns the user's primary (most-privileged) application role, if any. */
export function getPrimaryRole(roles: string[]): AppRole | null {
  return ROLE_PRIORITY.find((role) => roles.includes(role)) ?? null;
}

/** Human label for the primary role (e.g. "HiringManager" -> "Hiring Manager"). */
export function primaryRoleLabel(roles: string[]): string {
  const role = getPrimaryRole(roles);
  return role ? roleLabel(role) : 'Member';
}

/**
 * Navigation for the given roles: the union of every held role's items, ordered
 * by role priority and de-duplicated by url. A single-role user therefore sees
 * exactly that role's navigation; a multi-role user sees everything they can
 * actually reach, with no duplicate links.
 */
export function getNavigationForRoles(roles: string[]): NavItem[] {
  const seen = new Set<string>();
  const items: NavItem[] = [];
  for (const role of ROLE_PRIORITY) {
    if (!roles.includes(role)) continue;
    for (const item of ROLE_NAVIGATION[role]) {
      if (seen.has(item.url)) continue;
      seen.add(item.url);
      items.push(item);
    }
  }
  return items;
}
