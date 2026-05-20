import type { CategoryList, PatternDetail, SearchResult } from '../types';

const BASE = '/api';

async function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  const res = await fetch(`${BASE}${path}`, { signal });
  if (!res.ok) throw new Error(`API ${res.status}: ${res.statusText}`);
  return res.json() as Promise<T>;
}

/** GET /api/categories — all categories + pattern summaries (sidebar data) */
export const fetchCategories = (signal?: AbortSignal) =>
  get<CategoryList[]>('/categories', signal);

/** GET /api/patterns/{category}/{key} — full pattern detail */
export const fetchPattern = (categoryKey: string, patternKey: string, signal?: AbortSignal) =>
  get<PatternDetail>(`/patterns/${categoryKey}/${patternKey}`, signal);

/** GET /api/search?q=... — full-text search */
export const searchPatterns = (query: string, signal?: AbortSignal) =>
  get<SearchResult[]>(`/search?q=${encodeURIComponent(query)}`, signal);

/** POST /api/playground/run — compile and execute C# code */
export const runCode = async (code: string, signal?: AbortSignal): Promise<import('../types').RunResult> => {
  const res = await fetch('/api/playground/run', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ code }),
    signal,
  });
  if (!res.ok) throw new Error(`API ${res.status}: ${res.statusText}`);
  return res.json();
};
