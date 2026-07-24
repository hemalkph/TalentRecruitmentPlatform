import type { ReactNode } from 'react';
import { Card, CardContent, CardHeader } from '@/components/ui/card';
import { cn } from '@/lib/utils';

interface DashboardSectionProps {
  title: string;
  description?: ReactNode;
  /** Right-aligned header action (e.g. a "View all" link). */
  action?: ReactNode;
  children: ReactNode;
  /** Remove content horizontal padding (e.g. for a table that spans the card). */
  flush?: boolean;
  className?: string;
  contentClassName?: string;
}

/**
 * A titled dashboard panel rendered as a Card with a real <h2> heading (for
 * document structure without extra ARIA), an optional description and action,
 * and a content area. Grouping related content in one panel keeps the hierarchy
 * clear without turning every item into its own card.
 */
export function DashboardSection({
  title,
  description,
  action,
  children,
  flush = false,
  className,
  contentClassName,
}: DashboardSectionProps) {
  return (
    <Card className={className}>
      <CardHeader className="flex flex-row items-start justify-between gap-3 space-y-0">
        <div className="space-y-1">
          <h2 className="text-base font-semibold leading-none text-foreground">{title}</h2>
          {description ? <p className="text-sm text-muted-foreground">{description}</p> : null}
        </div>
        {action ? <div className="shrink-0">{action}</div> : null}
      </CardHeader>
      <CardContent className={cn(flush && 'px-0', contentClassName)}>{children}</CardContent>
    </Card>
  );
}
