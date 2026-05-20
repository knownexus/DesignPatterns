const KEYWORDS = new Set([
  'abstract','as','async','await','base','bool','break','byte','case','catch','char',
  'checked','class','const','continue','decimal','default','delegate','do','double',
  'else','enum','event','explicit','extern','false','finally','fixed','float','for',
  'foreach','get','goto','if','implicit','in','int','interface','internal','is','lock',
  'long','namespace','new','not','null','object','operator','out','override','params',
  'private','protected','public','readonly','record','ref','return','sbyte','sealed',
  'set','short','sizeof','stackalloc','static','string','struct','switch','this',
  'throw','true','try','typeof','uint','ulong','unchecked','unsafe','ushort','using',
  'var','virtual','void','volatile','when','where','while','yield','required','init',
  'with','and','or','nint','nuint','file',
]);

function esc(s: string) {
  return s.replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;');
}

function colorTokens(text: string) {
  return text.replace(/\b([a-zA-Z_]\w*)\b|\b(\d[\d.]*[mMfFdDlL]?)\b/g, (match, word, num) => {
    if (num)               return `<span class="hl-nm">${esc(match)}</span>`;
    if (KEYWORDS.has(word))return `<span class="hl-kw">${esc(word)}</span>`;
    if (/^[A-Z][a-zA-Z0-9]{1,}$/.test(word)) return `<span class="hl-ty">${esc(word)}</span>`;
    return esc(match);
  });
}

function colorizeLine(line: string): string {
  const parts: Array<{t: string; v: string}> = [];
  let buf = '', i = 0;
  while (i < line.length) {
    const ch = line[i];
    if ((ch === '"' || ch === "'") && line[i-1] !== '\\') {
      if (buf) { parts.push({t:'code', v:buf}); buf=''; }
      let str = ch; i++;
      while (i < line.length && !(line[i] === ch && line[i-1] !== '\\')) str += line[i++];
      str += i < line.length ? line[i++] : '';
      parts.push({t:'str', v:str});
    } else if (ch === '/' && line[i+1] === '/') {
      if (buf) { parts.push({t:'code', v:buf}); buf=''; }
      parts.push({t:'cm', v:line.slice(i)}); i = line.length;
    } else if (ch === '[') {
      const m = line.slice(i).match(/^\[[A-Za-z][^\]]*\]/);
      if (m) {
        if (buf) { parts.push({t:'code', v:buf}); buf=''; }
        parts.push({t:'at', v:m[0]}); i += m[0].length;
      } else { buf += ch; i++; }
    } else { buf += ch; i++; }
  }
  if (buf) parts.push({t:'code', v:buf});

  return parts.map(p => {
    switch (p.t) {
      case 'str':  return `<span class="hl-st">${esc(p.v)}</span>`;
      case 'cm':   return `<span class="hl-cm">${esc(p.v)}</span>`;
      case 'at':   return `<span class="hl-at">${esc(p.v)}</span>`;
      default:     return colorTokens(p.v);
    }
  }).join('');
}

export function highlightCSharp(code: string): string {
  return code.split('\n').map(colorizeLine).join('\n');
}

interface Props {
  code:     string;
  label?:   string;
  version?: string;
}

export default function CodeBlock({ code, label = 'C# Implementation', version = 'C# 12 · .NET 8' }: Props) {
  const copy = () => navigator.clipboard.writeText(code).catch(() => {});

  return (
    <div>
      <div className="code-hdr">
        <div className="mini-hdr" style={{ margin: 0 }}>{label}</div>
        {version && <div className="code-ver">{version}</div>}
      </div>
      <div className="code-wrap">
        <button className="copy-btn" onClick={copy}>Copy</button>
        <pre
          className="code-block"
          dangerouslySetInnerHTML={{ __html: highlightCSharp(code) }}
        />
      </div>
    </div>
  );
}
