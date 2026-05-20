import { useState } from 'react';
import type { PatternDetail, Tab } from '../types';
import CodeBlock from './CodeBlock';

interface Props {
  pattern: PatternDetail;
}

const TAB_LABELS: Record<Tab, string> = {
  overview:  'Overview',
  diagram:   'Diagram',
  concepts:  'Concepts',
  code:      'Code',
  setup:     'Setup',
  analysis:  'Analysis',
};

function formatNote(text: string) {
  // Bold **text** → <strong>
  return text
    .replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')
    .replace(/\*\*([^*]+)\*\*/g, '<strong style="color:#e2e8f0">$1</strong>');
}

export default function PatternDetailView({ pattern }: Props) {
  const availableTabs: Tab[] = [
    'overview',
    ...(pattern.diagram                          ? ['diagram'  as Tab] : []),
    ...(pattern.concepts.length > 0              ? ['concepts' as Tab] : []),
    'code',
    ...(pattern.packages.length > 0 || pattern.notes.length > 0 || pattern.configExample
                                                 ? ['setup'    as Tab] : []),
    'analysis',
  ];

  const [active, setActive] = useState<Tab>('overview');
  const tab = availableTabs.includes(active) ? active : 'overview';
  const color = pattern.categoryColor;

  return (
    <>
      {/* ── Header ─────────────────────────────────────────────────────── */}
      <div id="pat-header">
        <div id="pat-tags">
          {pattern.tags.map(t => (
            <span key={t} className="tag"
              style={{ background: `${color}18`, color, border: `1px solid ${color}30` }}>
              {t}
            </span>
          ))}
        </div>
        <div id="pat-title">{pattern.title}</div>
        <div id="pat-subtitle">{pattern.subtitle}</div>

        <div id="tabs">
          {availableTabs.map(t => (
            <button
              key={t}
              className={`tab-btn ${tab === t ? 'active' : ''}`}
              style={{ '--cc': color } as React.CSSProperties}
              onClick={() => setActive(t)}
            >
              {TAB_LABELS[t]}
            </button>
          ))}
        </div>
      </div>

      {/* ── Tab content ────────────────────────────────────────────────── */}
      <div id="tab-content">

        {tab === 'overview' && (
          <div>
            <p className="overview-text">{pattern.overview}</p>
            {pattern.concepts.length > 0 && (
              <div style={{ marginTop: 28 }}>
                <div className="mini-hdr">Key Concepts</div>
                <div className="concepts-grid">
                  {pattern.concepts.map(c => (
                    <div key={c.name} className="cc-card">
                      <div className="cc-name" style={{ color }}>{c.name}</div>
                      <div className="cc-desc">{c.description}</div>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        )}

        {tab === 'diagram' && pattern.diagram && (
          <div>
            <div className="mini-hdr">Architecture Diagram</div>
            <pre className="diagram-box">{pattern.diagram}</pre>
          </div>
        )}

        {tab === 'concepts' && (
          <div>
            {pattern.concepts.map((c, i) => (
              <div key={c.name} style={{
                marginBottom: 20, paddingBottom: 20,
                borderBottom: i < pattern.concepts.length - 1 ? '1px solid #131d30' : 'none',
              }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 8 }}>
                  <div style={{ width: 6, height: 6, borderRadius: '50%', background: color, flexShrink: 0 }} />
                  <div style={{ fontSize: 14, fontWeight: 600, color: '#e2e8f0', fontFamily: 'var(--font-sans)' }}>{c.name}</div>
                </div>
                <div style={{ fontSize: 13, color: '#64748b', lineHeight: 1.7, paddingLeft: 16, fontFamily: 'var(--font-sans)' }}>
                  {c.description}
                </div>
              </div>
            ))}
          </div>
        )}

        {tab === 'code' && <CodeBlock code={pattern.code} />}

        {tab === 'setup' && (
          <div>
            {pattern.packages.length > 0 && (
              <div className="setup-section">
                <div className="setup-section-title">NuGet Packages</div>
                {pattern.packages.map(pkg => (
                  <div key={pkg.name} className="pkg-card">
                    <div className="pkg-name">{pkg.name}</div>
                    <div className="pkg-desc">{pkg.description}</div>
                    <div className="pkg-cmd">
                      <span>{pkg.command}</span>
                      <button className="copy-small" onClick={() => navigator.clipboard.writeText(pkg.command).catch(() => {})}>
                        Copy
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}

            {pattern.notes.length > 0 && (
              <div className="setup-section">
                <div className="setup-section-title">Notes & Recommendations</div>
                {pattern.notes.map((note, i) => (
                  <div key={i} className="note-box"
                    dangerouslySetInnerHTML={{ __html: formatNote(note) }} />
                ))}
              </div>
            )}

            {pattern.configExample && (
              <div className="setup-section">
                <div className="setup-section-title">Configuration Example</div>
                <CodeBlock code={pattern.configExample} label="Configuration" version="" />
              </div>
            )}
          </div>
        )}

        {tab === 'analysis' && (
          <div>
            <div className="procon-grid">
              <div>
                <div className="pc-section-title" style={{ color: '#10b981' }}>+ Advantages</div>
                {pattern.pros.map(p => (
                  <div key={p} className="pc-item">
                    <span className="pc-sym" style={{ color: '#10b981' }}>+</span>
                    <span>{p}</span>
                  </div>
                ))}
              </div>
              <div>
                <div className="pc-section-title" style={{ color: '#ef4444' }}>− Trade-offs</div>
                {pattern.cons.map(c => (
                  <div key={c} className="pc-item">
                    <span className="pc-sym" style={{ color: '#ef4444' }}>−</span>
                    <span>{c}</span>
                  </div>
                ))}
              </div>
            </div>
            <div className="when-box" style={{ borderLeft: `3px solid ${color}` }}>
              <div className="when-title" style={{ color }}>When to use</div>
              <div className="when-text">{pattern.whenToUse}</div>
            </div>
          </div>
        )}

      </div>
    </>
  );
}
