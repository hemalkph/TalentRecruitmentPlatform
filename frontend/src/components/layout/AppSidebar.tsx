import { Link, useLocation } from 'react-router-dom';
import { useAuth } from '@/contexts/useAuth';
import { getNavigationForRoles, primaryRoleLabel } from './RoleNavigation';
import type { NavItem } from './RoleNavigation';
import { UserMenu } from './UserMenu';
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarRail,
} from '@/components/ui/sidebar';

/** Whether the current path activates a nav item (exact for `end`, prefix otherwise). */
function isItemActive(pathname: string, item: NavItem): boolean {
  if (item.end) return pathname === item.url;
  return pathname === item.url || pathname.startsWith(`${item.url}/`);
}

/**
 * The single role-aware application sidebar. Navigation items come from the
 * user's role(s); the brand and the current-role label sit in the header, and
 * the signed-in user's menu sits in the footer. The same component collapses to
 * an icon rail on desktop and to an off-canvas sheet on mobile (shadcn Sidebar).
 */
export function AppSidebar() {
  const { user } = useAuth();
  const location = useLocation();
  const roles = user?.roles ?? [];
  const navItems = getNavigationForRoles(roles);
  const roleText = primaryRoleLabel(roles);

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton size="lg" asChild>
              <Link to="/dashboard">
                <span
                  className="flex aspect-square size-8 items-center justify-center rounded-md bg-primary text-primary-foreground text-sm font-bold"
                  aria-hidden="true"
                >
                  TR
                </span>
                <div className="grid flex-1 text-left leading-tight">
                  <span className="truncate text-sm font-semibold text-foreground">
                    Talent Recruitment
                  </span>
                  <span className="truncate text-xs text-muted-foreground">{roleText} workspace</span>
                </div>
              </Link>
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarHeader>

      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupLabel>Menu</SidebarGroupLabel>
          <SidebarMenu>
            {navItems.map((item) => {
              const active = isItemActive(location.pathname, item);
              return (
                <SidebarMenuItem key={item.url}>
                  <SidebarMenuButton asChild isActive={active} tooltip={item.title}>
                    <Link to={item.url} aria-current={active ? 'page' : undefined}>
                      <item.icon />
                      <span>{item.title}</span>
                    </Link>
                  </SidebarMenuButton>
                </SidebarMenuItem>
              );
            })}
          </SidebarMenu>
        </SidebarGroup>
      </SidebarContent>

      <SidebarFooter>
        <UserMenu />
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  );
}
