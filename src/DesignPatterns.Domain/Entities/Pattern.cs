namespace DesignPatterns.Domain.Entities;

/// <summary>
/// A design pattern. All long-form text is stored as plain strings — no markup embedded
/// in the entity. Rendering decisions belong to the presentation layer.
/// </summary>
public sealed class Pattern
{
    public int    Id          { get; private set; }
    public string Key         { get; private set; } = default!;   // e.g. "ddd"
    public int    CategoryId  { get; private set; }
    public string CategoryKey { get; private set; } = default!;

    // ── Identity ─────────────────────────────────────────────────────────
    public string Title    { get; private set; } = default!;
    public string Subtitle { get; private set; } = default!;
    public int    Order    { get; private set; }

    // ── Long-form content (no hardcoded text — loaded from content/ files) ──
    public string  Overview { get; private set; } = default!;
    public string? Diagram  { get; private set; }
    public string  Code     { get; private set; } = default!;

    // ── Setup ─────────────────────────────────────────────────────────────
    public string? ConfigExample { get; private set; }

    // ── Analysis ──────────────────────────────────────────────────────────
    public string WhenToUse { get; private set; } = default!;

    // ── Navigation ────────────────────────────────────────────────────────
    public Category                Category    { get; private set; } = default!;
    private readonly List<Tag>     _tags       = [];
    private readonly List<Concept> _concepts   = [];
    private readonly List<Benefit> _pros       = [];
    private readonly List<Tradeoff>_cons       = [];
    private readonly List<NuGetPackage> _packages = [];
    private readonly List<SetupNote>    _notes    = [];

    public IReadOnlyList<Tag>          Tags     => _tags.AsReadOnly();
    public IReadOnlyList<Concept>      Concepts => _concepts.AsReadOnly();
    public IReadOnlyList<Benefit>      Pros     => _pros.AsReadOnly();
    public IReadOnlyList<Tradeoff>     Cons     => _cons.AsReadOnly();
    public IReadOnlyList<NuGetPackage> Packages => _packages.AsReadOnly();
    public IReadOnlyList<SetupNote>    Notes    => _notes.AsReadOnly();

    private Pattern() { }

    public static Pattern Create(
        string key,
        string categoryKey,
        int    categoryId,
        string title,
        string subtitle,
        int    order,
        string overview,
        string? diagram,
        string  code,
        string? configExample,
        string  whenToUse) => new()
    {
        Key           = key,
        CategoryKey   = categoryKey,
        CategoryId    = categoryId,
        Title         = title,
        Subtitle      = subtitle,
        Order         = order,
        Overview      = overview,
        Diagram       = diagram,
        Code          = code,
        ConfigExample = configExample,
        WhenToUse     = whenToUse,
    };

    public void AddTag(Tag tag)           => _tags.Add(tag);
    public void AddConcept(Concept c)     => _concepts.Add(c);
    public void AddPro(Benefit b)         => _pros.Add(b);
    public void AddCon(Tradeoff t)        => _cons.Add(t);
    public void AddPackage(NuGetPackage p)=> _packages.Add(p);
    public void AddNote(SetupNote n)      => _notes.Add(n);
}
