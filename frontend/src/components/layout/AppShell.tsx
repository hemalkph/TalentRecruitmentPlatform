import { Outlet } from 'react-router-dom';
import { AppSidebar } from './AppSidebar';
import { AppHeader } from './AppHeader';
import { SidebarInset, SidebarProvider } from '@/components/ui/sidebar';
import { Toaster } from '@/components/ui/sonner';

/**
 * The shared authenticated application shell: a single role-aware sidebar, a
 * sticky header with breadcrumbs, and the routed page content. Rendered once as
 * a layout route so every authenticated page shares the same chrome.
 *
 * The content region is a <div> (not <main>) so each routed page keeps its own
 * single <main> landmark — the redesigned dashboards, and the existing feature
 * pages, which are visually bridged into the shell via [data-app-shell] rules in
 * theme.css without being rewritten. `data-app-shell` also scopes shadcn's
 * border defaults to this subtree.
 */
export function AppShell() {
  return (
    <div data-app-shell>
      <a
        href="#app-content"
        className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-3 focus:z-50 focus:rounded-md focus:bg-primary focus:px-3 focus:py-2 focus:text-sm focus:font-medium focus:text-primary-foreground"
      >
        Skip to content
      </a>
      <SidebarProvider>
        <AppSidebar />
        <SidebarInset>
          <AppHeader />
          <div id="app-content" className="flex flex-1 flex-col p-4 sm:p-6">
            <Outlet />
          </div>
        </SidebarInset>
      </SidebarProvider>
      <Toaster position="top-right" />
    </div>
  );
}
