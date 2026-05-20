namespace DesignPatterns.Domain.Entities;

/// <summary>A searchable tag applied to a pattern (e.g. "CQRS", "GoF", "Behavioral").</summary>
public sealed class Tag
{
    public int    Id        { get; private set; }
    public int    PatternId { get; private set; }
    public string Name      { get; private set; } = default!;

    private Tag() { }
    public static Tag Create(int patternId, string name) =>
        new() { PatternId = patternId, Name = name };
}

/// <summary>A named concept explained within a pattern's overview (e.g. "Aggregate Root").</summary>
public sealed class Concept
{
    public int    Id          { get; private set; }
    public int    PatternId   { get; private set; }
    public string Name        { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public int    Order       { get; private set; }

    private Concept() { }
    public static Concept Create(int patternId, string name, string description, int order) =>
        new() { PatternId = patternId, Name = name, Description = description, Order = order };
}

/// <summary>An advantage of using this pattern.</summary>
public sealed class Benefit
{
    public int    Id        { get; private set; }
    public int    PatternId { get; private set; }
    public string Text      { get; private set; } = default!;
    public int    Order     { get; private set; }

    private Benefit() { }
    public static Benefit Create(int patternId, string text, int order) =>
        new() { PatternId = patternId, Text = text, Order = order };
}

/// <summary>A trade-off or disadvantage of using this pattern.</summary>
public sealed class Tradeoff
{
    public int    Id        { get; private set; }
    public int    PatternId { get; private set; }
    public string Text      { get; private set; } = default!;
    public int    Order     { get; private set; }

    private Tradeoff() { }
    public static Tradeoff Create(int patternId, string text, int order) =>
        new() { PatternId = patternId, Text = text, Order = order };
}

/// <summary>A NuGet package recommended for implementing this pattern.</summary>
public sealed class NuGetPackage
{
    public int    Id          { get; private set; }
    public int    PatternId   { get; private set; }
    public string Name        { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public string Command     { get; private set; } = default!;   // dotnet add package ...
    public int    Order       { get; private set; }

    private NuGetPackage() { }
    public static NuGetPackage Create(int patternId, string name, string desc, string cmd, int order) =>
        new() { PatternId = patternId, Name = name, Description = desc, Command = cmd, Order = order };
}

/// <summary>A free-text setup or recommendation note for a pattern.</summary>
public sealed class SetupNote
{
    public int    Id        { get; private set; }
    public int    PatternId { get; private set; }
    public string Text      { get; private set; } = default!;
    public int    Order     { get; private set; }

    private SetupNote() { }
    public static SetupNote Create(int patternId, string text, int order) =>
        new() { PatternId = patternId, Text = text, Order = order };
}
