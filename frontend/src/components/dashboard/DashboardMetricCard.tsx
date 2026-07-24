import type { ReactNode } from 'react';
import type { LucideIcon } from 'lucide-react';
import { Card, CardContent } from '@/components/ui/card';
import { cn } from '@/lib/utils';
import type { StatusTone } from './StatusBadge';

const iconToneClass: Record<StatusTone | 'primary', string> = {
  primary: 'bg-primary/10 text-primary',
  success: 'bg-success/10 text-success-foreground',
  warning: 'bg-warning/10 text-warning-foreground',
  danger: 'bg-danger/10 text-danger-foreground',
  info: 'bg-info/10 text-info-foreground',
  purple: 'bg-purple/10 text-purple-foreground',
  teal: 'bg-teal/10 text-teal-foreground',
  neutral: 'bg-muted text-muted-foreground',
};

interface DashboardMetricCardProps {
  label: string;
  value: ReactNode;
  icon?: LucideIcon;
  /** Tint for the icon chip. */
  tone?: StatusTone | 'primary';
  /** Optional supporting line under the value. */
  hint?: ReactNode;
  className?: string;
}

/**
 * A single KPI tile: large tabular-figure value with a label and an optional
 * tinted icon. Metric tiles are one of the few places a Card genuinely earns
 * its elevation.
 */
export function DashboardMetricCard({
  label,
  value,
  icon: Icon,
  tone = 'primary',
  hint,
  className,
}: DashboardMetricCardProps) {
  return (
    <Card className={cn('gap-0 py-4', className)}>
      <CardContent className="flex items-start justify-between gap-3 px-4">
        <div className="space-y-1">
          <p className="text-sm text-muted-foreground">{label}</p>
          <p className="text-2xl font-bold tracking-tight text-foreground tabular-nums">{value}</p>
          {hint ? <p className="text-xs text-muted-foreground">{hint}</p> : null}
        </div>
        {Icon ? (
          <span
            className={cn('flex size-9 shrink-0 items-center justify-center rounded-lg', iconToneClass[tone])}
            aria-hidden="true"
          >
            <Icon className="size-5" />
          </span>
        ) : null}
      </CardContent>
    </Card>
  );
}
