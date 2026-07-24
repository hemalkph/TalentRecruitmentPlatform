import { useEffect, useRef, useState } from 'react';
import { ApiError } from '@/services/apiClient';

export interface AsyncState<T> {
  data: T | null;
  loading: boolean;
  error: string | null;
}

function messageOf(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return 'Unable to reach the server. Please try again.';
}

/** Treat a 404 as "no record yet" (returns null) instead of an error. */
export function nullOn404<T>(error: unknown): T | null {
  if (error instanceof ApiError && error.status === 404) return null;
  throw error;
}

/**
 * Runs an async fetcher once on mount and tracks loading/error/data. A ref keeps
 * the latest fetcher without making it an effect dependency, so the request runs
 * exactly once (no re-fetch loops) — suitable for read-only dashboard panels.
 */
export function useAsyncData<T>(fetcher: () => Promise<T>): AsyncState<T> {
  const [state, setState] = useState<AsyncState<T>>({ data: null, loading: true, error: null });
  const fetcherRef = useRef(fetcher);
  fetcherRef.current = fetcher;

  useEffect(() => {
    let active = true;
    fetcherRef
      .current()
      .then((data) => {
        if (active) setState({ data, loading: false, error: null });
      })
      .catch((error: unknown) => {
        if (active) setState({ data: null, loading: false, error: messageOf(error) });
      });
    return () => {
      active = false;
    };
  }, []);

  return state;
}
