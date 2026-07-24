import { Link, useLocation } from 'react-router-dom';
import { useAuth } from '@/contexts/useAuth';
import { navGroupsForRoles, isNavItemActive, primaryRole, ROLE_LABELS } from './RoleNavigation';
import { initialsOf } from './UserMenu';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarRail,
} from '@/components/ui/sidebar';

/**
 * One role-aware sidebar. Navigation groups are derived from the roles the
 * authenticated user actually holds (see RoleNavigation), so a single
 * implementation serves candidates, recruiters, hiring managers and
 * administrators without duplicated sidebars.
 */
export function AppSidebar() {
  const { user } = useAuth();
  const { pathname } = useLocation();

  const roles = user?.roles ?? [];
  const groups = navGroupsForRoles(roles);
  const role = primaryRole(roles);
  const roleLabel = role ? ROLE_LABELS[role] : 'Member';

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton asChild size="lg" tooltip="Talent Recruitment Platform">
              <Link to="/dashboard">
                <img
                  src="/trp-logo-square.png"
                  alt=""
                  aria-hidden="true"
                  className="size-8 shrink-0 rounded-lg object-contain"
                />
                <span className="flex flex-col leading-tight">
                  <span className="text-sm font-semibold text-foreground">Talent Recruitment</span>
                  <span className="text-xs text-muted-foreground">{roleLabel} workspace</span>
                </span>
              </Link>
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarHeader>

      <SidebarContent>
        {groups.map((group, index) => (
          <SidebarGroup key={group.label || `group-${index}`}>
            {group.label && <SidebarGroupLabel>{group.label}</SidebarGroupLabel>}
            <SidebarGroupContent>
              <SidebarMenu>
                {group.items.map((item) => (
                  <SidebarMenuItem key={item.url}>
                    <SidebarMenuButton
                      asChild
                      isActive={isNavItemActive(item, pathname)}
                      tooltip={item.title}
                    >
                      <Link to={item.url}>
                        <item.icon />
                        <span>{item.title}</span>
                      </Link>
                    </SidebarMenuButton>
                  </SidebarMenuItem>
                ))}
              </SidebarMenu>
            </SidebarGroupContent>
          </SidebarGroup>
        ))}
      </SidebarContent>

      <SidebarFooter>
        <SidebarMenu>
          <SidebarMenuItem>
            <div className="flex items-center gap-2 rounded-md px-2 py-1.5 group-data-[collapsible=icon]:hidden">
              <Avatar className="size-8 rounded-lg">
                <AvatarFallback className="rounded-lg bg-secondary text-xs font-semibold text-secondary-foreground">
                  {user ? initialsOf(user.fullName) : '?'}
                </AvatarFallback>
              </Avatar>
              <div className="flex min-w-0 flex-col leading-tight">
                <span className="truncate text-sm font-medium text-foreground">
                  {user?.fullName ?? 'Account'}
                </span>
                <span className="truncate text-xs text-muted-foreground">{user?.email}</span>
              </div>
            </div>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  );
}
