import type { ReactNode } from 'react';
import { useIsMobile } from '@/hooks/use-mobile';
import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { cn } from '@/lib/utils';

export interface DataColumn<T> {
  key: string;
  header: string;
  cell: (row: T) => ReactNode;
  /** Extra classes for the header + body cell (e.g. text-right, tabular-nums). */
  className?: string;
  /** On the mobile card, don't repeat this column's label (e.g. it's the title). */
  primary?: boolean;
}

interface ResponsiveDataTableProps<T> {
  /** Screen-reader table description (visually hidden). */
  caption: string;
  columns: DataColumn<T>[];
  rows: T[];
  getRowKey: (row: T) => string;
}

/**
 * A single data table that renders as a real <table> on desktop and as a stacked
 * list of label/value cards on mobile — so dense tables never cause page-level
 * horizontal overflow. The desktop table keeps a visually-hidden caption for
 * screen readers.
 */
export function ResponsiveDataTable<T>({
  caption,
  columns,
  rows,
  getRowKey,
}: ResponsiveDataTableProps<T>) {
  const isMobile = useIsMobile();

  if (isMobile) {
    return (
      <ul className="flex flex-col gap-3" aria-label={caption}>
        {rows.map((row) => {
          const primary = columns.find((column) => column.primary);
          const rest = columns.filter((column) => !column.primary);
          return (
            <li
              key={getRowKey(row)}
              className="rounded-lg border border-border bg-card p-3 text-sm"
            >
              {primary ? (
                <div className="mb-2 font-semibold text-foreground">{primary.cell(row)}</div>
              ) : null}
              <dl className="grid gap-1.5">
                {rest.map((column) => (
                  <div key={column.key} className="flex items-start justify-between gap-3">
                    <dt className="text-xs uppercase tracking-wide text-muted-foreground">
                      {column.header}
                    </dt>
                    <dd className={cn('text-right text-foreground', column.className)}>
                      {column.cell(row)}
                    </dd>
                  </div>
                ))}
              </dl>
            </li>
          );
        })}
      </ul>
    );
  }

  return (
    <div className="w-full overflow-x-auto">
      <Table>
        <TableCaption className="sr-only">{caption}</TableCaption>
        <TableHeader>
          <TableRow>
            {columns.map((column) => (
              <TableHead key={column.key} className={column.className}>
                {column.header}
              </TableHead>
            ))}
          </TableRow>
        </TableHeader>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={getRowKey(row)}>
              {columns.map((column) => (
                <TableCell key={column.key} className={column.className}>
                  {column.cell(row)}
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
