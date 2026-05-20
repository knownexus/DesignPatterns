import { useState, useEffect } from 'react';
import type { Selection } from './types';
import { useCategories, usePattern } from './hooks/useData';
import Sidebar from './components/Sidebar';
import PatternDetail from './components/PatternDetail';
import SearchOverlay from './components/SearchOverlay';
import Playground from './components/Playground';

type Page = 'reference' | 'playground';

export default function App() {
  const [page, setPage] = useState<Page>('reference');

  const { data: categories, loading: catsLoading, error: catsError } = useCategories();

  const [selection, setSelection] = useState<Selection | null>(null);
  useEffect(() => {
    if (categories && categories.length > 0 && !selection) {
      const first = categories[0].patterns[0];
      if (first) setSelection({ categoryKey: categories[0].key, patternKey: first.key });
    }
  }, [categories, selection]);

  const { data: pattern, loading: patLoading } = usePattern(
    selection?.categoryKey ?? null,
    selection?.patternKey  ?? null
  );

  const [searchOpen, setSearchOpen] = useState(false);

  useEffect(() => {
    const handler = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault();
        if (page === 'reference') setSearchOpen(v => !v);
      }
      if (e.key === 'Escape') setSearchOpen(false);
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [page]);

  const handleSelect = (sel: Selection) => {
    setSelection(sel);
    setSearchOpen(false);
    setPage('reference');
  };

  return (
    <>
      {/* ── Top bar ────────────────────────────────────────────────────── */}
      <div id="topbar">
        <div style={{ display: 'flex', alignItems: 'center' }}>
          <div id="logo">C#</div>
          <div id="title-block">
            <h2>Design Patterns &amp; Architecture Reference</h2>
            <p>DDD · Clean Arch · CQRS · GoF · Enterprise Patterns</p>
          </div>
        </div>

        <div id="topbar-right">
          {/* Page nav */}
          <div className="nav-tabs">
            <button
              className={`nav-tab ${page === 'reference' ? 'active' : ''}`}
              onClick={() => { setPage('reference'); setSearchOpen(false); }}
            >
              ⊞ Reference
            </button>
            <button
              className={`nav-tab ${page === 'playground' ? 'active' : ''}`}
              onClick={() => { setPage('playground'); setSearchOpen(false); }}
            >
              ▶ Playground
            </button>
          </div>

          {page === 'reference' && (
            <button
              className={`top-btn ${searchOpen ? 'active' : ''}`}
              onClick={() => setSearchOpen(v => !v)}
              title="Ctrl+K"
            >
              {searchOpen ? '✕ Close' : '⌖ Search'}
            </button>
          )}
        </div>
      </div>

      {/* ── Search overlay (reference page only) ─────────────────────── */}
      {searchOpen && page === 'reference' && (
        <SearchOverlay
          onSelect={handleSelect}
          onClose={() => setSearchOpen(false)}
        />
      )}

      {/* ── Page: Reference ──────────────────────────────────────────── */}
      {page === 'reference' && (
        <div id="layout">
          {catsLoading && (
            <div className="sidebar" style={{ display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
              <div className="spinner" />
            </div>
          )}
          {categories && (
            <Sidebar
              categories={categories}
              selection={selection}
              onSelect={handleSelect}
            />
          )}

          <div id="main">
            {catsError && (
              <div className="error-state">
                <div style={{ fontSize: 24, marginBottom: 12 }}>⚠</div>
                <div style={{ color: '#ef4444', fontWeight: 600, marginBottom: 8 }}>Could not load patterns</div>
                <div style={{ color: '#64748b', fontSize: 12, maxWidth: 380, textAlign: 'center', lineHeight: 1.7 }}>
                  {catsError}. Is the backend running?
                </div>
              </div>
            )}
            {patLoading && !pattern && (
              <div className="loading-state"><div className="spinner" /></div>
            )}
            {pattern && <PatternDetail pattern={pattern} />}
          </div>
        </div>
      )}

      {/* ── Page: Playground ─────────────────────────────────────────── */}
      {page === 'playground' && <Playground />}
    </>
  );
}
