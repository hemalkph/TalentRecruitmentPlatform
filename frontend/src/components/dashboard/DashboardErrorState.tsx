import { AlertCircle, RotateCw } from 'lucide-react';
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert';
import { Button } from '@/components/ui/button';

interface DashboardErrorStateProps {
  title?: string;
  message: string;
  /** When provided, shows a Try again button. */
  onRetry?: () => void;
  className?: string;
}

/**
 * A screen-reader-announced error panel (shadcn Alert uses role="alert"), with a
 * direct message and an optional retry. Message copy is plain and active — no
 * "Oops!".
 */
export function DashboardErrorState({
  title = 'Something went wrong',
  message,
  onRetry,
  className,
}: DashboardErrorStateProps) {
  return (
    <Alert variant="destructive" className={className}>
      <AlertCircle />
      <AlertTitle>{title}</AlertTitle>
      <AlertDescription className="flex flex-col items-start gap-3">
        <span>{message}</span>
        {onRetry ? (
          <Button type="button" size="sm" variant="outline" onClick={onRetry}>
            <RotateCw />
            Try again
          </Button>
        ) : null}
      </AlertDescription>
    </Alert>
  );
}
