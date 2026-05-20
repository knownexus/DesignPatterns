namespace DesignPatterns.Domain.Entities;

/// <summary>
/// A top-level grouping of patterns (e.g. Architecture, Creational, Behavioral).
/// </summary>
public sealed class Category
{
    public int    Id    { get; private set; }
    public string Key   { get; private set; } = default!;  // e.g. "architecture"
    public string Label { get; private set; } = default!;  // e.g. "Architecture"
    public string Icon  { get; private set; } = default!;  // e.g. "[A]"
    public string Color { get; private set; } = default!;  // e.g. "#f59e0b"
    public int    Order { get; private set; }

    private readonly List<Pattern> _patterns = [];
    public IReadOnlyList<Pattern> Patterns => _patterns.AsReadOnly();

    private Category() { }

    public static Category Create(string key, string label, string icon, string color, int order) =>
        new() { Key = key, Label = label, Icon = icon, Color = color, Order = order };
}
