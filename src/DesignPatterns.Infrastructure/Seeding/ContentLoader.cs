using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesignPatterns.Infrastructure.Seeding;

/// <summary>
/// Reads the structured content/ directory and returns plain data models.
///
/// Directory layout expected:
///   content/
///     categories.json
///     patterns/
///       {categoryKey}/
///         {patternKey}/
///           meta.json        — { title, subtitle, tags[], order }
///           overview.md      — plain text overview
///           diagram.txt      — ASCII art diagram (optional)
///           example.cs       — C# code example
///           config.cs        — DI/config example (optional)
///           concepts.json    — [{ name, desc }]  (optional)
///           analysis.json    — { pros[], cons[], when }
///           packages.json    — [{ name, desc, cmd }]  (optional)
///           notes.json       — string[]  (optional)
/// </summary>
public sealed class ContentLoader
{
    private readonly string _contentRoot;

    /// <summary>
    /// Reads the structured content/ directory and returns plain data models.
    ///
    /// Directory layout expected:
    ///   content/
    ///     categories.json
    ///     patterns/
    ///       {categoryKey}/
    ///         {patternKey}/
    ///           meta.json        — { title, subtitle, tags[], order }
    ///           overview.md      — plain text overview
    ///           diagram.txt      — ASCII art diagram (optional)
    ///           example.cs       — C# code example
    ///           config.cs        — DI/config example (optional)
    ///           concepts.json    — [{ name, desc }]  (optional)
    ///           analysis.json    — { pros[], cons[], when }
    ///           packages.json    — [{ name, desc, cmd }]  (optional)
    ///           notes.json       — string[]  (optional)
    /// </summary>
    public ContentLoader(string contentRoot)
    {
        _contentRoot = Directory.GetParent(Directory.GetParent(Directory.GetCurrentDirectory()).FullName).FullName;
    }

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // ─── Public API ──────────────────────────────────────────────────────────

    public IReadOnlyList<CategorySeed> LoadCategories()
    {
        var path = Path.Combine(_contentRoot, "content", "categories.json");
        if (!File.Exists(path))
            throw new FileNotFoundException($"categories.json not found at {path}. " +
                "Ensure the content/ directory is present relative to the working directory.");

        var raw  = File.ReadAllText(path);
        var dict = JsonSerializer.Deserialize<Dictionary<string, CategoryMeta>>(raw, _json)
                   ?? throw new InvalidDataException("categories.json is empty or malformed.");

        return dict
            .Select((kv, i) => new CategorySeed(kv.Key, kv.Value.Label, kv.Value.Icon, kv.Value.Color, kv.Value.Order ?? i))
            .OrderBy(c => c.Order)
            .ToList();
    }

    public IReadOnlyList<PatternSeed> LoadPatterns()
    {
        var patternsRoot = Path.Combine(_contentRoot,"content", "patterns");
        if (!Directory.Exists(patternsRoot))
            throw new DirectoryNotFoundException($"patterns/ directory not found at {patternsRoot}.");

        var results = new List<PatternSeed>();

        foreach (var catDir in Directory.GetDirectories(patternsRoot).OrderBy(d => d))
        {
            var catKey = Path.GetFileName(catDir);

            foreach (var patDir in Directory.GetDirectories(catDir).OrderBy(d => d))
            {
                var patKey = Path.GetFileName(patDir);

                try
                {
                    results.Add(LoadPattern(catKey, patKey, patDir));
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        $"Failed to load pattern '{catKey}/{patKey}': {ex.Message}", ex);
                }
            }
        }

        return results;
    }

    // ─── Private helpers ─────────────────────────────────────────────────────

    private PatternSeed LoadPattern(string catKey, string patKey, string dir)
    {
        // Required
        var meta     = ReadJson<MetaFile>(dir, "meta.json")
                       ?? throw new FileNotFoundException($"meta.json missing in {dir}");
        var overview = ReadText(dir, "overview.md")
                       ?? throw new FileNotFoundException($"overview.md missing in {dir}");
        var code     = ReadText(dir, "example.cs") ?? string.Empty;
        var analysis = ReadJson<AnalysisFile>(dir, "analysis.json") ?? new AnalysisFile();

        // Optional
        var diagram    = ReadText(dir, "diagram.txt");
        var config     = ReadText(dir, "config.cs");
        var concepts   = ReadJson<List<ConceptFile>>(dir, "concepts.json");
        var packages   = ReadJson<List<PackageFile>>(dir, "packages.json");
        var notes      = ReadJson<List<string>>(dir, "notes.json");

        return new PatternSeed(
            CategoryKey:  catKey,
            Key:          patKey,
            Title:        meta.Title ?? patKey,
            Subtitle:     meta.Subtitle ?? string.Empty,
            Tags:         meta.Tags ?? [],
            Order:        meta.Order ?? 0,
            Overview:     overview.Trim(),
            Diagram:      diagram?.Trim(),
            Code:         code.Trim(),
            ConfigExample:config?.Trim(),
            WhenToUse:    analysis.When ?? string.Empty,
            Pros:         analysis.Pros ?? [],
            Cons:         analysis.Cons ?? [],
            Concepts:     concepts?.Select(c => (c.Name ?? "", c.Desc ?? "")).ToList() ?? [],
            Packages:     packages?.Select(p => (p.Name ?? "", p.Desc ?? "", p.Cmd ?? "")).ToList() ?? [],
            Notes:        notes ?? []
        );
    }

    private string? ReadText(string dir, string file)
    {
        var path = Path.Combine(dir, file);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    private T? ReadJson<T>(string dir, string file) where T : class
    {
        var path = Path.Combine(dir, file);
        if (!File.Exists(path)) return null;
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), _json);
    }

    // ─── File shape models (private, only used for deserialization) ──────────

    private sealed class CategoryMeta
    {
        public string Label { get; set; } = "";
        public string Icon  { get; set; } = "[?]";
        public string Color { get; set; } = "#94a3b8";
        public int?   Order { get; set; }
    }

    private sealed class MetaFile
    {
        public string?        Title    { get; set; }
        public string?        Subtitle { get; set; }
        public List<string>?  Tags     { get; set; }
        public int?           Order    { get; set; }
    }

    private sealed class AnalysisFile
    {
        public List<string>? Pros { get; set; }
        public List<string>? Cons { get; set; }
        public string?       When { get; set; }
    }

    private sealed class ConceptFile
    {
        public string? Name { get; set; }
        public string? Desc { get; set; }
    }

    private sealed class PackageFile
    {
        public string? Name { get; set; }
        public string? Desc { get; set; }
        public string? Cmd  { get; set; }
    }
}

// ─── Seed data models (plain records, no EF dependency) ──────────────────────

public sealed record CategorySeed(
    string Key,
    string Label,
    string Icon,
    string Color,
    int    Order
);

public sealed record PatternSeed(
    string              CategoryKey,
    string              Key,
    string              Title,
    string              Subtitle,
    List<string>        Tags,
    int                 Order,
    string              Overview,
    string?             Diagram,
    string              Code,
    string?             ConfigExample,
    string              WhenToUse,
    List<string>        Pros,
    List<string>        Cons,
    List<(string Name, string Desc)>                Concepts,
    List<(string Name, string Desc, string Cmd)>   Packages,
    List<string>                                    Notes
);
