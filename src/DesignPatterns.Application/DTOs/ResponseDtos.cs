namespace DesignPatterns.Application.DTOs;

// ─── Category listing ─────────────────────────────────────────────────────────

public record CategoryListDto(
    string Key,
    string Label,
    string Icon,
    string Color,
    int    Order,
    IReadOnlyList<PatternSummaryDto> Patterns
);

/// <summary>Lightweight pattern info for the sidebar — no code or full text.</summary>
public record PatternSummaryDto(
    string              Key,
    string              CategoryKey,
    string              Title,
    string              Subtitle,
    IReadOnlyList<string> Tags,
    int                 Order
);

// ─── Full pattern detail ──────────────────────────────────────────────────────

public record PatternDetailDto(
    string              Key,
    string              CategoryKey,
    string              CategoryLabel,
    string              CategoryColor,
    string              Title,
    string              Subtitle,
    IReadOnlyList<string>     Tags,
    string              Overview,
    string?             Diagram,
    string              Code,
    string?             ConfigExample,
    string              WhenToUse,
    IReadOnlyList<ConceptDto>      Concepts,
    IReadOnlyList<string>          Pros,
    IReadOnlyList<string>          Cons,
    IReadOnlyList<NuGetPackageDto> Packages,
    IReadOnlyList<string>          Notes
);

public record ConceptDto(string Name, string Description);

public record NuGetPackageDto(string Name, string Description, string Command);

// ─── Search results ───────────────────────────────────────────────────────────

public record SearchResultDto(
    string CategoryKey,
    string CategoryLabel,
    string CategoryColor,
    string PatternKey,
    string Title,
    string Subtitle,
    IReadOnlyList<string> Tags
);
