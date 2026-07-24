/** Shared, locale-aware date formatting for dashboard views. */

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}

export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString(undefined, {
    dateStyle: 'medium',
    timeStyle: 'short',
  });
}

/** Whole-number percentage from a 0–1 or 0–100 value already in percent units. */
export function formatPercent(value: number): string {
  return `${Math.round(value)}%`;
}
