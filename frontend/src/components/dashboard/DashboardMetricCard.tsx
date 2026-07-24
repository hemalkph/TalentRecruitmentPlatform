import type { ComponentType, ReactNode, SVGProps } from 'react';
import { Card } from '@/components/ui/card';
import { cn } from '@/lib/utils';

interface DashboardMetricCardProps {
  label: string;
  value: ReactNode;
  icon?: ComponentType<SVGProps<SVGSVGElement>>;
  hint?: string;
  className?: string;
}

/** A single labelled metric tile built on the shadcn Card. */
export function DashboardMetricCard({
  label,
  value,
  icon: Icon,
  hint,
  className,
}: DashboardMetricCardProps) {
  return (
    <Card className={cn('gap-0 p-4 sm:p-5', className)}>
      <div className="flex items-start justify-between gap-3">
        <div className="space-y-1">
          <p className="text-sm font-medium text-muted-foreground">{label}</p>
          <p className="text-2xl font-bold tracking-tight text-foreground tabular-nums">{value}</p>
          {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
        </div>
        {Icon && (
          <span className="flex size-9 items-center justify-center rounded-lg bg-accent text-accent-foreground">
            <Icon className="size-5" />
          </span>
        )}
      </div>
    </Card>
  );
}
