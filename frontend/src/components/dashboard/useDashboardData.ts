import { useEffect, useState } from 'react';
import { ApiError } from '@/services/apiClient';

interface DashboardDataState<T> {
  data: T | null;
  loading: boolean;
  error: string | null;
}

/**
 * Loads a dashboard's data through a (memoised) async loader and exposes
 * loading / error / data plus a `reload`. Keeps every dashboard's fetching
 * consistent and avoids duplicating effect + state boilerplate. The `loader`
 * must be stable (wrap it in useCallback) so the effect only re-runs on reload.
 */
export function useDashboardData<T>(loader: () => Promise<T>) {
  const [state, setState] = useState<DashboardDataState<T>>({
    data: null,
    loading: true,
    error: null,
  });
  const [nonce, setNonce] = useState(0);

  useEffect(() => {
    let cancelled = false;
    setState((current) => ({ ...current, loading: true, error: null }));
    loader()
      .then((data) => {
        if (!cancelled) setState({ data, loading: false, error: null });
      })
      .catch((err) => {
        if (cancelled) return;
        const message =
          err instanceof ApiError ? err.message : 'Unable to load this dashboard right now.';
        setState({ data: null, loading: false, error: message });
      });
    return () => {
      cancelled = true;
    };
  }, [loader, nonce]);

  return { ...state, reload: () => setNonce((value) => value + 1) };
}
