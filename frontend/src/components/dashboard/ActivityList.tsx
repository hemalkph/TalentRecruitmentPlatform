import type { ReactNode } from 'react';
import type { LucideIcon } from 'lucide-react';
import { cn } from '@/lib/utils';
import type { StatusTone } from './StatusBadge';

const dotToneClass: Record<StatusTone, string> = {
  success: 'bg-success/10 text-success-foreground',
  warning: 'bg-warning/10 text-warning-foreground',
  danger: 'bg-danger/10 text-danger-foreground',
  info: 'bg-info/10 text-info-foreground',
  purple: 'bg-purple/10 text-purple-foreground',
  teal: 'bg-teal/10 text-teal-foreground',
  neutral: 'bg-muted text-muted-foreground',
};

export interface ActivityItem {
  id: string;
  icon: LucideIcon;
  tone?: StatusTone;
  title: ReactNode;
  description?: ReactNode;
  /** Pre-formatted timestamp text. */
  timestamp?: string;
  /** Optional trailing content (e.g. a status badge). */
  trailing?: ReactNode;
}

/**
 * A vertical timeline-style list for recent activity (applications, audit
 * events, …). Each row leads with a tinted icon; the primary text carries the
 * meaning so it never relies on colour alone.
 */
export function ActivityList({ items }: { items: ActivityItem[] }) {
  return (
    <ul className="flex flex-col divide-y divide-border">
      {items.map((item) => (
        <li key={item.id} className="flex items-start gap-3 py-3 first:pt-0 last:pb-0">
          <span
            className={cn(
              'mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-full',
              dotToneClass[item.tone ?? 'neutral'],
            )}
            aria-hidden="true"
          >
            <item.icon className="size-4" />
          </span>
          <div className="min-w-0 flex-1">
            <p className="text-sm font-medium text-foreground text-pretty">{item.title}</p>
            {item.description ? (
              <p className="text-sm text-muted-foreground text-pretty">{item.description}</p>
            ) : null}
            {item.timestamp ? (
              <p className="mt-0.5 text-xs text-muted-foreground tabular-nums">{item.timestamp}</p>
            ) : null}
          </div>
          {item.trailing ? <div className="shrink-0">{item.trailing}</div> : null}
        </li>
      ))}
    </ul>
  );
}
