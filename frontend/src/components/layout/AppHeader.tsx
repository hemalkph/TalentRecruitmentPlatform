import { AppBreadcrumbs } from './AppBreadcrumbs';
import { Separator } from '@/components/ui/separator';
import { SidebarTrigger } from '@/components/ui/sidebar';

/**
 * Sticky application header: the sidebar toggle and the route breadcrumb trail.
 * Intentionally free of notification / settings controls — no such feature
 * exists in the application yet, and the shell must not present dead affordances.
 */
export function AppHeader() {
  return (
    <header className="sticky top-0 z-10 flex h-14 shrink-0 items-center gap-2 border-b border-border bg-background/95 backdrop-blur supports-[backdrop-filter]:bg-background/80">
      <div className="flex items-center gap-2 px-3 sm:px-4">
        <SidebarTrigger className="-ml-1" />
        <Separator orientation="vertical" className="mr-1 data-[orientation=vertical]:h-5" />
        <AppBreadcrumbs />
      </div>
    </header>
  );
}
