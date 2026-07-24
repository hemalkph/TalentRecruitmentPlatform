// Small formatting helpers shared across the job pages.

/** Formats an optional salary range with its currency, or a fallback. */
export function formatSalary(
  min: number | null,
  max: number | null,
  currency: string | null,
): string {
  if (min == null && max == null) return 'Not specified';
  const code = currency ? `${currency} ` : '';
  const num = (n: number) => n.toLocaleString();
  if (min != null && max != null) return `${code}${num(min)} – ${num(max)}`;
  if (min != null) return `From ${code}${num(min)}`;
  return `Up to ${code}${num(max as number)}`;
}

/** Formats an ISO instant as a locale date, or a fallback when absent. */
export function formatDate(iso: string | null, fallback = '—'): string {
  if (!iso) return fallback;
  const date = new Date(iso);
  return Number.isNaN(date.getTime()) ? fallback : date.toLocaleDateString();
}

/** Formats an ISO instant as a locale date + time, or a fallback when absent. */
export function formatDateTime(iso: string | null, fallback = '—'): string {
  if (!iso) return fallback;
  const date = new Date(iso);
  return Number.isNaN(date.getTime()) ? fallback : date.toLocaleString();
}
