import type { StatusCount } from '@/types/analytics';

/**
 * Accessible horizontal breakdown of status counts. The proportional bar is
 * decorative (aria-hidden); the label and numeric count carry the meaning, so
 * nothing depends on colour alone.
 */
export function StatusBreakdownList({
  counts,
  labelMap,
  emptyLabel = 'No data yet.',
}: {
  counts: StatusCount[];
  labelMap?: Record<string, string>;
  emptyLabel?: string;
}) {
  if (counts.length === 0) {
    return <p className="text-sm text-muted-foreground">{emptyLabel}</p>;
  }

  const max = counts.reduce((m, c) => Math.max(m, c.count), 0);

  return (
    <ul className="space-y-2.5">
      {counts.map((c) => (
        <li
          key={c.status}
          className="grid grid-cols-[minmax(6rem,9rem)_1fr_auto] items-center gap-3"
        >
          <span className="truncate text-sm text-foreground">{labelMap?.[c.status] ?? c.status}</span>
          <span className="h-2 overflow-hidden rounded-full bg-muted" aria-hidden="true">
            <span
              className="block h-full rounded-full bg-primary"
              style={{ width: max > 0 ? `${(c.count / max) * 100}%` : '0%' }}
            />
          </span>
          <span className="text-sm font-semibold tabular-nums text-foreground">{c.count}</span>
        </li>
      ))}
    </ul>
  );
}
