import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface DashboardPageHeaderProps {
  /** Small uppercase label above the title (optional). */
  eyebrow?: string;
  title: string;
  description?: ReactNode;
  /** Right-aligned actions (buttons, links). Wrap to a new row on small screens. */
  actions?: ReactNode;
  className?: string;
}

/**
 * Consistent page header for dashboards and detail pages: an accessible <h1>,
 * an optional lead description, and an optional actions cluster that reflows
 * below the title on small screens.
 */
export function DashboardPageHeader({
  eyebrow,
  title,
  description,
  actions,
  className,
}: DashboardPageHeaderProps) {
  return (
    <div className={cn('flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between', className)}>
      <div className="space-y-1">
        {eyebrow ? (
          <p className="text-xs font-semibold uppercase tracking-wider text-primary">{eyebrow}</p>
        ) : null}
        <h1 className="text-2xl font-bold tracking-tight text-foreground text-balance">{title}</h1>
        {description ? (
          <p className="max-w-prose text-sm text-muted-foreground text-pretty">{description}</p>
        ) : null}
      </div>
      {actions ? <div className="flex flex-wrap items-center gap-2">{actions}</div> : null}
    </div>
  );
}
