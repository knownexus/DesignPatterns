using DesignPatterns.Application.DTOs;
using DesignPatterns.Domain.Entities;
using DesignPatterns.Domain.Repositories;

namespace DesignPatterns.Application.Queries;

/// <summary>
/// Returns all categories and their patterns (lightweight — for sidebar + initial load).
/// </summary>
public sealed class GetCategoriesQuery(ICategoryRepository categories, IPatternRepository patterns)
{
    public async Task<IReadOnlyList<CategoryListDto>> ExecuteAsync(CancellationToken ct = default)
    {
        var cats   = await categories.GetAllAsync(ct);
        var allPats = await patterns.GetAllAsync(ct);

        var patternsByCat = allPats
            .GroupBy(p => p.CategoryKey)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.Order).ToList());

        return cats
            .OrderBy(c => c.Order)
            .Select(c => new CategoryListDto(
                Key:      c.Key,
                Label:    c.Label,
                Icon:     c.Icon,
                Color:    c.Color,
                Order:    c.Order,
                Patterns: patternsByCat.TryGetValue(c.Key, out var pats)
                    ? pats.Select(ToSummary).ToList()
                    : []
            ))
            .ToList();
    }

    private static PatternSummaryDto ToSummary(Pattern p) => new(
        Key:         p.Key,
        CategoryKey: p.CategoryKey,
        Title:       p.Title,
        Subtitle:    p.Subtitle,
        Tags:        p.Tags.Select(t => t.Name).ToList(),
        Order:       p.Order
    );
}

/// <summary>
/// Returns the full detail of a single pattern by category + pattern key.
/// </summary>
public sealed class GetPatternDetailQuery(
    ICategoryRepository categories,
    IPatternRepository  patterns)
{
    public async Task<PatternDetailDto?> ExecuteAsync(
        string categoryKey,
        string patternKey,
        CancellationToken ct = default)
    {
        var pattern  = await patterns.GetByKeyAsync(categoryKey, patternKey, ct);
        if (pattern is null) return null;

        var category = await categories.GetByKeyAsync(categoryKey, ct);

        return new PatternDetailDto(
            Key:           pattern.Key,
            CategoryKey:   pattern.CategoryKey,
            CategoryLabel: category?.Label ?? pattern.CategoryKey,
            CategoryColor: category?.Color ?? "#94a3b8",
            Title:         pattern.Title,
            Subtitle:      pattern.Subtitle,
            Tags:          pattern.Tags.Select(t => t.Name).ToList(),
            Overview:      pattern.Overview,
            Diagram:       pattern.Diagram,
            Code:          pattern.Code,
            ConfigExample: pattern.ConfigExample,
            WhenToUse:     pattern.WhenToUse,
            Concepts:      pattern.Concepts
                               .OrderBy(c => c.Order)
                               .Select(c => new ConceptDto(c.Name, c.Description))
                               .ToList(),
            Pros:          pattern.Pros.OrderBy(b => b.Order).Select(b => b.Text).ToList(),
            Cons:          pattern.Cons.OrderBy(t => t.Order).Select(t => t.Text).ToList(),
            Packages:      pattern.Packages
                               .OrderBy(p => p.Order)
                               .Select(p => new NuGetPackageDto(p.Name, p.Description, p.Command))
                               .ToList(),
            Notes:         pattern.Notes.OrderBy(n => n.Order).Select(n => n.Text).ToList()
        );
    }
}

/// <summary>
/// Full-text search across all patterns.
/// </summary>
public sealed class SearchPatternsQuery(
    ICategoryRepository categories,
    IPatternRepository  patterns)
{
    public async Task<IReadOnlyList<SearchResultDto>> ExecuteAsync(
        string query,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var hits = await patterns.SearchAsync(query.Trim(), ct);
        var cats  = (await categories.GetAllAsync(ct))
                        .ToDictionary(c => c.Key);

        return hits.Select(p =>
        {
            cats.TryGetValue(p.CategoryKey, out var cat);
            return new SearchResultDto(
                CategoryKey:   p.CategoryKey,
                CategoryLabel: cat?.Label ?? p.CategoryKey,
                CategoryColor: cat?.Color ?? "#94a3b8",
                PatternKey:    p.Key,
                Title:         p.Title,
                Subtitle:      p.Subtitle,
                Tags:          p.Tags.Select(t => t.Name).ToList()
            );
        }).ToList();
    }
}
