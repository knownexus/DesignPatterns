import { useState, useEffect, useCallback } from 'react';
import { fetchCategories, fetchPattern, searchPatterns } from '../api/client';
import type { CategoryList, PatternDetail, SearchResult } from '../types';

// ─── Generic async hook ───────────────────────────────────────────────────────

interface AsyncState<T> {
  data:    T | null;
  loading: boolean;
  error:   string | null;
}

function useAsync<T>(
  fn: (signal: AbortSignal) => Promise<T>,
  deps: React.DependencyList
): AsyncState<T> & { reload: () => void } {
  const [state, setState] = useState<AsyncState<T>>({ data: null, loading: true, error: null });
  const [tick, setTick] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setState(s => ({ ...s, loading: true, error: null }));

    fn(controller.signal)
      .then(data => setState({ data, loading: false, error: null }))
      .catch(err => {
        if (err?.name === 'AbortError') return;
        setState({ data: null, loading: false, error: err?.message ?? 'Unknown error' });
      });

    return () => controller.abort();
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, tick]);

  const reload = useCallback(() => setTick(t => t + 1), []);
  return { ...state, reload };
}

// ─── Domain hooks ─────────────────────────────────────────────────────────────

export function useCategories() {
  return useAsync(signal => fetchCategories(signal), []);
}

export function usePattern(categoryKey: string | null, patternKey: string | null) {
  return useAsync(
    signal => {
      if (!categoryKey || !patternKey) return Promise.resolve(null as unknown as PatternDetail);
      return fetchPattern(categoryKey, patternKey, signal);
    },
    [categoryKey, patternKey]
  );
}

export function useSearch(query: string) {
  const [results, setResults] = useState<SearchResult[]>([]);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!query.trim()) { setResults([]); return; }

    const controller = new AbortController();
    const timer = setTimeout(() => {
      setLoading(true);
      searchPatterns(query, controller.signal)
        .then(r => { setResults(r); setLoading(false); })
        .catch(err => { if (err?.name !== 'AbortError') setLoading(false); });
    }, 200); // debounce

    return () => { clearTimeout(timer); controller.abort(); };
  }, [query]);

  return { results, loading };
}
