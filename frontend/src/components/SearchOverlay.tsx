import { useRef, useEffect, useState } from 'react';
import { useSearch } from '../hooks/useData';
import type { Selection } from '../types';

interface Props {
  onSelect: (sel: Selection) => void;
  onClose:  () => void;
}

export default function SearchOverlay({ onSelect, onClose }: Props) {
  const [query, setQuery] = useState('');
  const { results, loading } = useSearch(query);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => { inputRef.current?.focus(); }, []);

  const handleSelect = (categoryKey: string, patternKey: string) => {
    onSelect({ categoryKey, patternKey });
    onClose();
  };

  return (
    <div id="search-bar" className="visible">
      <input
        ref={inputRef}
        id="search-input"
        value={query}
        onChange={e => setQuery(e.target.value)}
        placeholder="Search patterns, concepts, tags…"
        onKeyDown={e => e.key === 'Escape' && onClose()}
      />

      {query.trim() && (
        <div id="search-results">
          {loading && (
            <div style={{ color: '#3a4a6a', fontSize: 12, padding: '4px 0' }}>Searching…</div>
          )}
          {!loading && results.length === 0 && (
            <div style={{ color: '#3a4a6a', fontSize: 12, padding: '4px 0' }}>
              No results for &ldquo;{query}&rdquo;
            </div>
          )}
          {results.map(r => (
            <div
              key={`${r.categoryKey}-${r.patternKey}`}
              className="sr"
              onClick={() => handleSelect(r.categoryKey, r.patternKey)}
            >
              <div className="sr-cat" style={{ color: r.categoryColor }}>{r.categoryLabel}</div>
              <div className="sr-title">{r.title}</div>
              <div className="sr-sub">{r.subtitle}</div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
