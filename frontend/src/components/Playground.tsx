import { useState, useRef, useCallback, useEffect } from 'react';
import type { RunResult, CompileError } from '../types';
import { runCode } from '../api/client';

// ─── Starter snippets ─────────────────────────────────────────────────────────

const SNIPPETS: Record<string, { label: string; code: string }> = {
  hello: {
    label: 'Hello World',
    code: `Console.WriteLine("Hello, World!");
Console.WriteLine($"Today is {DateTime.Now:dddd, MMMM d}");`,
  },
  linq: {
    label: 'LINQ',
    code: `var numbers = Enumerable.Range(1, 20);

var result = numbers
    .Where(n => n % 2 == 0)
    .Select(n => n * n)
    .Where(n => n > 50)
    .ToList();

Console.WriteLine("Even squares > 50:");
result.ForEach(n => Console.WriteLine($"  {n}"));`,
  },
  classes: {
    label: 'Classes & Records',
    code: `record Point(double X, double Y)
{
    public double DistanceTo(Point other) =>
        Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2));

    public override string ToString() => $"({X}, {Y})";
}

var a = new Point(0, 0);
var b = new Point(3, 4);

Console.WriteLine($"Point A: {a}");
Console.WriteLine($"Point B: {b}");
Console.WriteLine($"Distance: {a.DistanceTo(b)}");`,
  },
  generics: {
    label: 'Generics & Collections',
    code: `var stack = new Stack<string>();
stack.Push("first");
stack.Push("second");
stack.Push("third");

Console.WriteLine($"Stack has {stack.Count} items");
while (stack.TryPop(out var item))
    Console.WriteLine($"  Popped: {item}");

var dict = new Dictionary<string, int>
{
    ["apple"]  = 3,
    ["banana"] = 1,
    ["cherry"] = 2,
};

var sorted = dict.OrderBy(kv => kv.Value);
foreach (var (key, val) in sorted)
    Console.WriteLine($"  {key}: {val}");`,
  },
  pattern: {
    label: 'Pattern Matching',
    code: `object[] items = [42, "hello", 3.14, true, null, new List<int> { 1, 2, 3 }];

foreach (var item in items)
{
    var description = item switch
    {
        int n when n > 10  => $"large int: {n}",
        int n              => $"small int: {n}",
        string s           => $"string of length {s.Length}",
        double d           => $"double: {d:F2}",
        bool b             => $"bool: {b}",
        null               => "null value",
        IList<int> list    => $"int list with {list.Count} items",
        _                  => $"unknown: {item}",
    };
    Console.WriteLine(description);
}`,
  },
  async: {
    label: 'Async / Await',
    code: `async Task<string> FetchDataAsync(string id, int delayMs)
{
    await Task.Delay(delayMs);
    return $"Data for {id} (fetched in {delayMs}ms)";
}

var sw = System.Diagnostics.Stopwatch.StartNew();

// Run concurrently
var tasks = new[]
{
    FetchDataAsync("user-1",  100),
    FetchDataAsync("order-5", 150),
    FetchDataAsync("product-9", 80),
};

var results = await Task.WhenAll(tasks);
sw.Stop();

foreach (var r in results)
    Console.WriteLine(r);

Console.WriteLine($"All done in {sw.ElapsedMilliseconds}ms");`,
  },
};

// ─── Line numbers helper ──────────────────────────────────────────────────────

function LineNumbers({ code, errorLines }: { code: string; errorLines: Set<number> }) {
  const lines = code.split('\n');
  return (
    <div className="pg-linenums" aria-hidden>
      {lines.map((_, i) => (
        <div
          key={i}
          className={`pg-linenum ${errorLines.has(i) ? 'error' : ''}`}
        >
          {i + 1}
        </div>
      ))}
    </div>
  );
}

// ─── Output panel ─────────────────────────────────────────────────────────────

function OutputPanel({ result, running }: { result: RunResult | null; running: boolean }) {
  if (running) {
    return (
      <div className="pg-output-wrap">
        <div className="pg-output-hdr">
          <span className="pg-output-label">Output</span>
          <span className="pg-status compiling">● Compiling…</span>
        </div>
        <div className="pg-output-body pg-output-empty">
          <div className="spinner" style={{ width: 20, height: 20 }} />
        </div>
      </div>
    );
  }

  if (!result) {
    return (
      <div className="pg-output-wrap">
        <div className="pg-output-hdr">
          <span className="pg-output-label">Output</span>
          <span className="pg-status idle">○ Ready</span>
        </div>
        <div className="pg-output-body pg-output-empty">
          <div style={{ color: '#3a4a6a', fontSize: 12, textAlign: 'center' }}>
            Press <kbd>Run</kbd> or <kbd>Ctrl+Enter</kbd> to execute
          </div>
        </div>
      </div>
    );
  }

  const { status, output, stderr, errorMessage, errorType, stackTrace, errors, timeoutSeconds } = result;

  const statusEl = {
    Success:      <span className="pg-status success">✓ Success</span>,
    CompileError: <span className="pg-status error">✕ Compile error</span>,
    RuntimeError: <span className="pg-status error">✕ Runtime error</span>,
    Timeout:      <span className="pg-status timeout">⏱ Timed out</span>,
  }[status];

  return (
    <div className="pg-output-wrap">
      <div className="pg-output-hdr">
        <span className="pg-output-label">Output</span>
        {statusEl}
      </div>
      <div className="pg-output-body">

        {/* ── Success output ── */}
        {status === 'Success' && (
          <>
            {output ? (
              <pre className="pg-stdout">{output}</pre>
            ) : (
              <div style={{ color: '#3a4a6a', fontSize: 12, fontStyle: 'italic' }}>
                (no output)
              </div>
            )}
            {stderr && (
              <div style={{ marginTop: 12 }}>
                <div className="pg-section-label" style={{ color: '#f59e0b' }}>stderr</div>
                <pre className="pg-stderr">{stderr}</pre>
              </div>
            )}
          </>
        )}

        {/* ── Compile errors ── */}
        {status === 'CompileError' && errors.length > 0 && (
          <div>
            {errors.map((e, i) => (
              <div key={i} className="pg-error-item">
                <div className="pg-error-loc">
                  Line {e.line + 1}, Col {e.column + 1}
                </div>
                <div className="pg-error-msg">{e.message}</div>
              </div>
            ))}
          </div>
        )}

        {/* ── Runtime error ── */}
        {status === 'RuntimeError' && (
          <div>
            <div className="pg-error-item">
              <div className="pg-error-loc">{errorType}</div>
              <div className="pg-error-msg">{errorMessage}</div>
            </div>
            {stackTrace && (
              <details style={{ marginTop: 12 }}>
                <summary className="pg-section-label" style={{ cursor: 'pointer', userSelect: 'none' }}>
                  Stack trace
                </summary>
                <pre className="pg-stack">{stackTrace}</pre>
              </details>
            )}
          </div>
        )}

        {/* ── Timeout ── */}
        {status === 'Timeout' && (
          <div className="pg-error-item">
            <div className="pg-error-loc">Timeout</div>
            <div className="pg-error-msg">{errorMessage ?? `Exceeded ${timeoutSeconds}s limit`}</div>
          </div>
        )}

      </div>
    </div>
  );
}

// ─── Main Playground component ────────────────────────────────────────────────

export default function Playground() {
  const [code,    setCode]    = useState(SNIPPETS.hello.code);
  const [result,  setResult]  = useState<RunResult | null>(null);
  const [running, setRunning] = useState(false);
  const abortRef              = useRef<AbortController | null>(null);
  const textareaRef           = useRef<HTMLTextAreaElement>(null);

  const errorLines = new Set<number>(
    result?.status === 'CompileError'
      ? result.errors.map(e => e.line)
      : []
  );

  const run = useCallback(async () => {
    if (running) return;
    abortRef.current?.abort();
    const ctrl = new AbortController();
    abortRef.current = ctrl;

    setRunning(true);
    setResult(null);
    try {
      const r = await runCode(code, ctrl.signal);
      setResult(r);
    } catch (err: unknown) {
      if ((err as { name?: string })?.name !== 'AbortError') {
        setResult({
          status:         'RuntimeError',
          output:         null,
          stderr:         null,
          errorType:      'NetworkError',
          errorMessage:   (err as Error)?.message ?? 'Unknown error',
          stackTrace:     null,
          errors:         [],
          timeoutSeconds: null,
        });
      }
    } finally {
      setRunning(false);
    }
  }, [code, running]);

  // Ctrl+Enter to run
  useEffect(() => {
    const handler = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
        e.preventDefault();
        run();
      }
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [run]);

  // Tab key inserts spaces in the editor
  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Tab') {
      e.preventDefault();
      const ta    = textareaRef.current!;
      const start = ta.selectionStart;
      const end   = ta.selectionEnd;
      const next  = code.slice(0, start) + '    ' + code.slice(end);
      setCode(next);
      requestAnimationFrame(() => {
        ta.selectionStart = ta.selectionEnd = start + 4;
      });
    }
  };

  const loadSnippet = (key: string) => {
    setCode(SNIPPETS[key].code);
    setResult(null);
  };

  const clearOutput = () => setResult(null);

  return (
    <div className="pg-root">

      {/* ── Toolbar ─────────────────────────────────────────────────────── */}
      <div className="pg-toolbar">
        <div className="pg-snippets">
          <span className="pg-toolbar-label">Examples:</span>
          {Object.entries(SNIPPETS).map(([key, s]) => (
            <button
              key={key}
              className={`pg-snippet-btn ${code === s.code ? 'active' : ''}`}
              onClick={() => loadSnippet(key)}
            >
              {s.label}
            </button>
          ))}
        </div>

        <div className="pg-toolbar-actions">
          {result && (
            <button className="pg-clear-btn" onClick={clearOutput}>
              Clear
            </button>
          )}
          <button
            className={`pg-run-btn ${running ? 'running' : ''}`}
            onClick={run}
            disabled={running}
          >
            {running ? '◼ Running…' : '▶ Run'}
          </button>
        </div>
      </div>

      {/* ── Split pane ──────────────────────────────────────────────────── */}
      <div className="pg-split">

        {/* Editor */}
        <div className="pg-editor-wrap">
          <div className="pg-editor-hdr">
            <span className="pg-editor-label">C# Editor</span>
            <span className="pg-hint">Ctrl+Enter to run · Tab to indent</span>
          </div>
          <div className="pg-editor-body">
            <LineNumbers code={code} errorLines={errorLines} />
            <textarea
              ref={textareaRef}
              className={`pg-editor ${errorLines.size > 0 ? 'has-errors' : ''}`}
              value={code}
              onChange={e => { setCode(e.target.value); setResult(null); }}
              onKeyDown={handleKeyDown}
              spellCheck={false}
              autoCapitalize="off"
              autoCorrect="off"
              autoComplete="off"
            />
          </div>
        </div>

        {/* Output */}
        <OutputPanel result={result} running={running} />
      </div>

      {/* ── Footer note ─────────────────────────────────────────────────── */}
      <div className="pg-footer">
        Sandbox: .NET {process.env.NODE_ENV === 'production' ? '9' : '9'} · 5s timeout ·
        console output captured · file system, network and process APIs blocked
      </div>
    </div>
  );
}
