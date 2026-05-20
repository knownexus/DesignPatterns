using DesignPatterns.Domain.Entities;

namespace DesignPatterns.Domain.Repositories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
    Task<Category?>               GetByKeyAsync(string key, CancellationToken ct = default);
}

public interface IPatternRepository
{
    /// <summary>All patterns for sidebar / listing — includes tags but not full content.</summary>
    Task<IReadOnlyList<Pattern>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Full pattern detail including all related data.</summary>
    Task<Pattern?> GetByKeyAsync(string categoryKey, string patternKey, CancellationToken ct = default);

    /// <summary>Full-text search across title, subtitle, overview, tags.</summary>
    Task<IReadOnlyList<Pattern>> SearchAsync(string query, CancellationToken ct = default);
}
