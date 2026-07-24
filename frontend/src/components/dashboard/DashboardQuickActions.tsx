import { Link } from 'react-router-dom';
import type { ComponentType, SVGProps } from 'react';
import { Button } from '@/components/ui/button';

export interface QuickAction {
  label: string;
  to: string;
  icon?: ComponentType<SVGProps<SVGSVGElement>>;
  primary?: boolean;
}

/** A row of primary/secondary navigation actions for a dashboard. */
export function DashboardQuickActions({ actions }: { actions: readonly QuickAction[] }) {
  return (
    <div className="flex flex-wrap gap-2">
      {actions.map((action) => (
        <Button
          key={`${action.to}-${action.label}`}
          asChild
          size="sm"
          variant={action.primary ? 'default' : 'outline'}
        >
          <Link to={action.to}>
            {action.icon && <action.icon className="size-4" />}
            {action.label}
          </Link>
        </Button>
      ))}
    </div>
  );
}
