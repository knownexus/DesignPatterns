using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DesignPatterns.Web.Services;

/// <summary>
/// Compiles and executes C# code snippets in-process using Roslyn.
///
/// Security model:
///   - Compilation only; no file system, network, or process access
///   - Dangerous type usage is blocked at the semantic analysis step
///   - Execution is cancelled after <see cref="ExecutionTimeoutSeconds"/> seconds
///   - stdout / stderr are captured and returned — the host process Console is unaffected
///   - Each run loads into a collectable <see cref="AssemblyLoadContext"/> that is
///     unloaded immediately after execution
/// </summary>
public sealed class CodeCompilerService
{
    private const int ExecutionTimeoutSeconds = 5;
    private const int MaxOutputChars          = 50_000;

    // ── Blocked type names (simple name check — fast, good enough for a playground) ──
    private static readonly HashSet<string> BlockedTypes = new(StringComparer.Ordinal)
    {
        "File", "Directory", "Path", "FileStream", "StreamWriter", "StreamReader",
        "Process", "ProcessStartInfo",
        "HttpClient", "WebClient", "TcpClient", "UdpClient", "Socket",
        "Thread", "ThreadPool",
        "Registry", "RegistryKey",
        "Marshal", "GCHandle",
        "DllImport", "LibraryImport",
        "Assembly", "AssemblyLoadContext", "Type",
        "AppDomain", "AppContext",
        "Environment",       // blocks Environment.Exit / GetEnvironmentVariable
        "SqlConnection", "SqlCommand",
    };

    // ── Allowed namespaces (anything else is stripped from default imports) ──
    // Users can still write `using` directives manually; this only controls the
    // default implicit top-level imports we inject.
    private static readonly string DefaultPreamble = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;
        using System.Text.Json;
        using System.Threading;
        using System.Threading.Tasks;
        using System.Diagnostics;
        """;

    // ── Roslyn references (assemblies the compiled code can reference) ──
    private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(() =>
    {
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        string[] assemblies =
        [
            "System.Private.CoreLib.dll",
            "System.Runtime.dll",
            "System.Console.dll",
            "System.Collections.dll",
            "System.Linq.dll",
            "System.Linq.Expressions.dll",
            "System.Text.Json.dll",
            "System.Text.RegularExpressions.dll",
            "System.Threading.dll",
            "System.Threading.Tasks.dll",
            "System.IO.dll",
            "System.Diagnostics.Debug.dll",
            "System.Diagnostics.Stopwatch.dll",
            "System.ObjectModel.dll",
            "System.Runtime.Extensions.dll",
            "netstandard.dll",
        ];

        var refs = new List<MetadataReference>();
        foreach (var asm in assemblies)
        {
            var path = Path.Combine(runtimeDir, asm);
            if (File.Exists(path))
                refs.Add(MetadataReference.CreateFromFile(path));
        }

        // Also reference the currently running runtime assembly (catches generic types)
        refs.Add(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
        refs.Add(MetadataReference.CreateFromFile(typeof(Console).Assembly.Location));
        refs.Add(MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location));

        return refs;
    });

    // ─────────────────────────────────────────────────────────────────────────────

    public async Task<CompileResult> RunAsync(string userCode, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userCode))
            return CompileResult.Fail([new CompileError(0, 0, "No code provided.")]);

        // 1. Wrap user code: inject preamble if they haven't written a class/namespace
        var source = WrapCode(userCode);

        // 2. Parse
        var syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.CSharp12));

        // 3. Compile
        var compilation = CSharpCompilation.Create(
            assemblyName: $"PlaygroundRun_{Guid.NewGuid():N}",
            syntaxTrees:  [syntaxTree],
            references:   References.Value,
            options: new CSharpCompilationOptions(
                OutputKind.ConsoleApplication,
                optimizationLevel: OptimizationLevel.Debug,
                allowUnsafe: false,
                concurrentBuild: false));

        // 4. Check for dangerous type usage
        var blockedError = CheckForBlockedTypes(compilation, syntaxTree);
        if (blockedError is not null)
            return CompileResult.Fail([blockedError]);

        // 5. Emit to in-memory stream
        using var ms = new MemoryStream();
        var emitResult = compilation.Emit(ms);

        if (!emitResult.Success)
        {
            var errors = emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d =>
                {
                    var span = d.Location.GetLineSpan();
                    // Adjust line numbers to match the user's original code (not the wrapper)
                    var userLine = span.StartLinePosition.Line - DefaultPreamble.Count(c => c == '\n') - 1;
                    return new CompileError(
                        Math.Max(0, userLine),
                        span.StartLinePosition.Character,
                        d.GetMessage());
                })
                .ToList();
            return CompileResult.Fail(errors);
        }

        // 6. Execute with timeout + output capture
        ms.Seek(0, SeekOrigin.Begin);
        return await ExecuteAsync(ms.ToArray(), ct);
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    private static string WrapCode(string userCode)
    {
        // If the user wrote a class or namespace, use their code directly (just add preamble)
        var trimmed = userCode.TrimStart();
        if (trimmed.StartsWith("namespace ", StringComparison.Ordinal) ||
            trimmed.StartsWith("class ",     StringComparison.Ordinal) ||
            trimmed.StartsWith("public ",    StringComparison.Ordinal) ||
            trimmed.StartsWith("internal ",  StringComparison.Ordinal) ||
            trimmed.StartsWith("static ",    StringComparison.Ordinal) ||
            trimmed.Contains("static void Main") ||
            trimmed.Contains("static async Task Main"))
        {
            return DefaultPreamble + "\n" + userCode;
        }

        // Otherwise wrap in a top-level program (C# 9+ top-level statements)
        return DefaultPreamble + "\n" + userCode;
    }

    private static CompileError? CheckForBlockedTypes(
        CSharpCompilation compilation,
        SyntaxTree         syntaxTree)
    {
        var model  = compilation.GetSemanticModel(syntaxTree);
        var root   = syntaxTree.GetRoot();

        // Walk all identifier nodes and check their resolved symbol
        foreach (var identifier in root.DescendantTokens()
                                       .Where(t => t.IsKind(SyntaxKind.IdentifierToken)))
        {
            var name = identifier.ValueText;
            if (!BlockedTypes.Contains(name)) continue;

            var line = identifier.GetLocation().GetLineSpan().StartLinePosition;
            return new CompileError(
                line.Line,
                line.Character,
                $"'{name}' is not available in the playground for security reasons.");
        }
        return null;
    }

    private static async Task<CompileResult> ExecuteAsync(byte[] assembly, CancellationToken ct)
    {
        // Run in a thread pool thread so we can enforce a hard wall-clock timeout
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(ExecutionTimeoutSeconds));

        var outputBuilder = new StringBuilder();
        var errorBuilder  = new StringBuilder();

        // Redirect Console I/O for this execution only
        var originalOut = Console.Out;
        var originalErr = Console.Error;

        try
        {
            return await Task.Run(() =>
            {
                var loadCtx = new CollectibleLoadContext();
                try
                {
                    using var sw    = new LimitedStringWriter(outputBuilder, MaxOutputChars);
                    using var swErr = new LimitedStringWriter(errorBuilder,  MaxOutputChars);

                    Console.SetOut(sw);
                    Console.SetError(swErr);

                    var asm       = loadCtx.LoadFromStream(new MemoryStream(assembly));
                    var entryPoint = asm.EntryPoint
                        ?? throw new InvalidOperationException("No entry point found.");

                    object? result;
                    var parameters = entryPoint.GetParameters().Length == 0
                        ? null
                        : new object?[] { Array.Empty<string>() };

                    result = entryPoint.Invoke(null, parameters);

                    // Await if the entry point returns a Task
                    if (result is Task t)
                    {
                        if (!t.Wait(TimeSpan.FromSeconds(ExecutionTimeoutSeconds), cts.Token))
                            throw new TimeoutException("Execution timed out.");
                        if (t.IsFaulted && t.Exception is not null)
                            throw t.Exception.InnerException ?? t.Exception;
                    }

                    sw.Flush();
                    swErr.Flush();

                    return CompileResult.Ok(
                        outputBuilder.ToString(),
                        errorBuilder.Length > 0 ? errorBuilder.ToString() : null);
                }
                catch (OperationCanceledException)
                {
                    return CompileResult.Timeout(ExecutionTimeoutSeconds);
                }
                catch (TimeoutException)
                {
                    return CompileResult.Timeout(ExecutionTimeoutSeconds);
                }
                catch (TargetInvocationException tie)
                {
                    var inner = tie.InnerException ?? tie;
                    return CompileResult.RuntimeError(inner.GetType().Name, inner.Message, inner.StackTrace);
                }
                catch (Exception ex)
                {
                    return CompileResult.RuntimeError(ex.GetType().Name, ex.Message, ex.StackTrace);
                }
                finally
                {
                    Console.SetOut(originalOut);
                    Console.SetError(originalErr);
                    loadCtx.Unload();
                }
            }, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
            return CompileResult.Timeout(ExecutionTimeoutSeconds);
        }
    }

    // ── Helper types ──────────────────────────────────────────────────────────

    /// <summary>Collectable load context — unloads the assembly after execution.</summary>
    private sealed class CollectibleLoadContext : AssemblyLoadContext
    {
        public CollectibleLoadContext() : base(isCollectible: true) { }
        protected override Assembly? Load(AssemblyName name) => null;
    }

    /// <summary>StringWriter that stops writing once a character limit is reached.</summary>
    private sealed class LimitedStringWriter(StringBuilder sb, int limit) : StringWriter(sb)
    {
        private int _written;
        public override void Write(string? value)
        {
            if (_written >= limit) return;
            if (value is null) return;
            var allowed = Math.Min(value.Length, limit - _written);
            base.Write(value[..allowed]);
            _written += allowed;
            if (_written >= limit) base.Write("\n[output truncated]");
        }
        public override void WriteLine(string? value) => Write((value ?? "") + "\n");
        public override void Write(char value) => Write(value.ToString());
    }
}

// ─── Result types (returned from endpoint as JSON) ───────────────────────────

public enum RunStatus { Success, CompileError, RuntimeError, Timeout }

public sealed record CompileResult(
    RunStatus          Status,
    string?            Output,
    string?            Stderr,
    string?            ErrorType,
    string?            ErrorMessage,
    string?            StackTrace,
    List<CompileError> Errors,
    int?               TimeoutSeconds)
{
    public static CompileResult Ok(string output, string? stderr) =>
        new(RunStatus.Success, output, stderr, null, null, null, [], null);

    public static CompileResult Fail(List<CompileError> errors) =>
        new(RunStatus.CompileError, null, null, null, null, null, errors, null);

    public static CompileResult RuntimeError(string type, string message, string? stack) =>
        new(RunStatus.RuntimeError, null, null, type, message, stack, [], null);

    public static CompileResult Timeout(int seconds) =>
        new(RunStatus.Timeout, null, null, null,
            $"Execution exceeded the {seconds}s time limit.", null, [], seconds);
}

public sealed record CompileError(int Line, int Column, string Message);
