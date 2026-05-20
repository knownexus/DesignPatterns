import type { CategoryList, Selection } from '../types';

interface Props {
  categories: CategoryList[];
  selection:  Selection | null;
  onSelect:   (sel: Selection) => void;
}

export default function Sidebar({ categories, selection, onSelect }: Props) {
  return (
    <nav className="sidebar">
      {categories.map(cat => (
        <div key={cat.key}>
          <div className="sec-hdr">
            <span style={{ color: cat.color, fontSize: 11 }}>{cat.icon}</span>
            <span>{cat.label}</span>
          </div>

          {cat.patterns.map(pat => {
            const active = selection?.categoryKey === cat.key && selection?.patternKey === pat.key;
            return (
              <div
                key={pat.key}
                className={`nav-item ${active ? 'active' : ''}`}
                style={{ borderLeftColor: active ? cat.color : 'transparent' }}
                onClick={() => onSelect({ categoryKey: cat.key, patternKey: pat.key })}
              >
                <div className="nav-label">{pat.title}</div>
              </div>
            );
          })}
        </div>
      ))}
    </nav>
  );
}
