import type { ReactNode } from 'react';
import { SidebarInset, SidebarProvider } from '@/components/ui/sidebar';
import { TooltipProvider } from '@/components/ui/tooltip';
import { AppSidebar } from './AppSidebar';
import { AppHeader } from './AppHeader';
import '@/styles/shell-pages.css';

/**
 * Shared authenticated application shell: a collapsible, role-aware sidebar, a
 * top bar with breadcrumbs and the user menu, and a content region. Each page
 * supplies its own `<main>` landmark, so the shell renders children in a plain
 * container. The `app-shell` class scopes the Tailwind reset so the rest of the
 * app (landing, auth) is never affected.
 */
export function AppShell({ children }: { children: ReactNode }) {
  return (
    <TooltipProvider delayDuration={200}>
      <div className="app-shell font-sans">
        <SidebarProvider>
          <AppSidebar />
          <SidebarInset>
            <AppHeader />
            <div className="flex min-w-0 flex-1 flex-col">{children}</div>
          </SidebarInset>
        </SidebarProvider>
      </div>
    </TooltipProvider>
  );
}
