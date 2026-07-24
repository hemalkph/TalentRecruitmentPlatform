import type { ReactNode } from 'react';

interface DashboardPageHeaderProps {
  title: string;
  description?: string;
  /** Optional actions rendered on the right (e.g. primary buttons). */
  actions?: ReactNode;
}

/**
 * Consistent page-level heading for dashboard pages: a clear H1, an optional
 * supporting description, and an optional actions area. Kept separate from the
 * top app header (which carries breadcrumbs and the user menu).
 */
export function DashboardPageHeader({ title, description, actions }: DashboardPageHeaderProps) {
  return (
    <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div className="space-y-1">
        <h1 className="text-2xl font-bold tracking-tight text-foreground">{title}</h1>
        {description && <p className="text-sm text-muted-foreground">{description}</p>}
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </div>
  );
}
