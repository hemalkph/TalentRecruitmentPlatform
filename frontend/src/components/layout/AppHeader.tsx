import { SidebarTrigger } from '@/components/ui/sidebar';
import { Separator } from '@/components/ui/separator';
import { AppBreadcrumbs } from './AppBreadcrumbs';
import { UserMenu } from './UserMenu';

/**
 * Top application bar: the sidebar toggle (also the mobile drawer trigger),
 * breadcrumbs for the current location, and the user menu with logout.
 */
export function AppHeader() {
  return (
    <header className="sticky top-0 z-10 flex h-14 shrink-0 items-center gap-2 border-b bg-background/95 px-3 backdrop-blur supports-[backdrop-filter]:bg-background/75 sm:px-4">
      <SidebarTrigger className="-ml-1" />
      <Separator orientation="vertical" className="mr-1 !h-5" />
      <div className="min-w-0 flex-1 overflow-hidden">
        <AppBreadcrumbs />
      </div>
      <UserMenu />
    </header>
  );
}
