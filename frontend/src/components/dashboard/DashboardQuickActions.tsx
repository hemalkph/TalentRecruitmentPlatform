import { Link } from 'react-router-dom';
import type { LucideIcon } from 'lucide-react';
import { ArrowRight } from 'lucide-react';
import { Card } from '@/components/ui/card';
import { cn } from '@/lib/utils';

export interface QuickAction {
  title: string;
  description?: string;
  to: string;
  icon: LucideIcon;
}

interface DashboardQuickActionsProps {
  actions: QuickAction[];
  className?: string;
}

/**
 * A compact grid of primary next-steps, each linking to a real route. Cards use
 * a subtle hover lift and a trailing arrow to read as navigational.
 */
export function DashboardQuickActions({ actions, className }: DashboardQuickActionsProps) {
  return (
    <div className={cn('grid gap-3 sm:grid-cols-2 xl:grid-cols-3', className)}>
      {actions.map((action) => (
        <Card
          key={action.to}
          className="group gap-0 py-0 transition-colors hover:border-primary/40 hover:bg-accent/40"
        >
          <Link
            to={action.to}
            className="flex items-center gap-3 rounded-xl p-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
          >
            <span
              className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary"
              aria-hidden="true"
            >
              <action.icon className="size-5" />
            </span>
            <span className="min-w-0 flex-1">
              <span className="block text-sm font-semibold text-foreground">{action.title}</span>
              {action.description ? (
                <span className="block truncate text-xs text-muted-foreground">
                  {action.description}
                </span>
              ) : null}
            </span>
            <ArrowRight className="size-4 shrink-0 text-muted-foreground transition-transform group-hover:translate-x-0.5" />
          </Link>
        </Card>
      ))}
    </div>
  );
}
