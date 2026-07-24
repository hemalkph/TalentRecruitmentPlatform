import { LogOut } from 'lucide-react';
import { useAuth } from '@/contexts/useAuth';
import { primaryRole, ROLE_LABELS } from './RoleNavigation';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';

/** Two-letter initials from a full name, for the avatar fallback. */
export function initialsOf(fullName: string): string {
  const parts = fullName.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

/**
 * Header user control: avatar with initials, name and role, and a dropdown whose
 * only action is logging out. Logout uses the existing auth context; the
 * protected-route guard then redirects to the login page.
 */
export function UserMenu() {
  const { user, logout } = useAuth();
  if (!user) return null;

  const role = primaryRole(user.roles);
  const roleLabel = role ? ROLE_LABELS[role] : 'Member';

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          variant="ghost"
          className="h-auto gap-2 px-1.5 py-1.5 sm:px-2"
          aria-label={`Account menu for ${user.fullName}`}
        >
          <Avatar className="size-8 rounded-lg">
            <AvatarFallback className="rounded-lg bg-primary text-xs font-semibold text-primary-foreground">
              {initialsOf(user.fullName)}
            </AvatarFallback>
          </Avatar>
          <span className="hidden flex-col items-start leading-tight sm:flex">
            <span className="max-w-[10rem] truncate text-sm font-medium text-foreground">
              {user.fullName}
            </span>
            <span className="text-xs text-muted-foreground">{roleLabel}</span>
          </span>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-60">
        <DropdownMenuLabel className="font-normal">
          <div className="flex flex-col gap-0.5">
            <span className="text-sm font-medium text-foreground">{user.fullName}</span>
            <span className="truncate text-xs text-muted-foreground">{user.email}</span>
            <span className="mt-1 text-xs text-muted-foreground">Role: {roleLabel}</span>
          </div>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={() => logout()}>
          <LogOut className="size-4" />
          Log out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
