using System.Data;
using DesignPatterns.Domain.Entities;
using DesignPatterns.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DesignPatterns.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(AppDbContext db) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await db.Categories.OrderBy(c => c.Order).ToListAsync(ct);
        return list;
    }

    public Task<Category?> GetByKeyAsync(string key, CancellationToken ct = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.Key == key, ct);
}

public sealed class PatternRepository(AppDbContext db) : IPatternRepository
{
    /// <summary>Lightweight list — tags only, no heavy text. Used for sidebar.</summary>
    public async Task<IReadOnlyList<Pattern>> GetAllAsync(CancellationToken ct = default)
    {
        return await db.Patterns
                       .Include(p => p.Tags)
                       .OrderBy(p => p.Order)
                       .ToListAsync(ct);
    }

    /// <summary>Full pattern with all related data for the detail view.</summary>
    public Task<Pattern?> GetByKeyAsync(string categoryKey, string patternKey, CancellationToken ct = default) =>
        db.Patterns
          .Include(p => p.Category)
          .Include(p => p.Tags)
          .Include(p => p.Concepts.OrderBy(c => c.Order))
          .Include(p => p.Pros.OrderBy(b => b.Order))
          .Include(p => p.Cons.OrderBy(t => t.Order))
          .Include(p => p.Packages.OrderBy(pk => pk.Order))
          .Include(p => p.Notes.OrderBy(n => n.Order))
          .FirstOrDefaultAsync(
              p => p.CategoryKey == categoryKey && p.Key == patternKey, ct);

    /// <summary>
    /// Full-text search using SQLite FTS5 via raw ADO.NET.
    /// FTS5 MATCH clauses cannot be parameterised through EF Core — we use
    /// ADO.NET directly and sanitise the query string ourselves.
    /// Falls back to EF LIKE search if the FTS table has not been created yet.
    /// </summary>
    public async Task<IReadOnlyList<Pattern>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];

        // Sanitise — strip chars that would break FTS5 syntax
        var clean = new string(query
            .Where(c => char.IsLetterOrDigit(c) || c == ' ')
            .ToArray())
            .Trim();

        if (string.IsNullOrEmpty(clean)) return [];

        // Prefix-search: each word gets a trailing * so "strateg" matches "strategy"
        var ftsQuery = string.Join(" ",
            clean.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                 .Select(w => $"\"{w}\"*"));

        try
        {
            var ids = await RunFtsQueryAsync(ftsQuery, ct);
            if (ids.Count == 0) return [];

            var patterns = await db.Patterns
                .Include(p => p.Tags)
                .Where(p => ids.Contains(p.Id))
                .ToListAsync(ct);

            // Preserve FTS rank order
            return ids.Select(id => patterns.FirstOrDefault(p => p.Id == id))
                      .OfType<Pattern>()
                      .ToList();
        }
        catch
        {
            // FTS table not yet available — fall back to simple LIKE search
            return await db.Patterns
                .Include(p => p.Tags)
                .Where(p =>
                    EF.Functions.Like(p.Title,    $"%{clean}%") ||
                    EF.Functions.Like(p.Subtitle, $"%{clean}%") ||
                    EF.Functions.Like(p.Overview, $"%{clean}%"))
                .OrderBy(p => p.Order)
                .ToListAsync(ct);
        }
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private async Task<List<int>> RunFtsQueryAsync(string ftsQuery, CancellationToken ct)
    {
        var ids    = new List<int>();
        var conn   = db.Database.GetDbConnection();
        var wasOpen = conn.State == ConnectionState.Open;

        if (!wasOpen) await conn.OpenAsync(ct);
        try
        {
            using var cmd = conn.CreateCommand();
            // PatternId is stored as TEXT in the FTS5 content-less table
            cmd.CommandText =
                $"SELECT CAST(PatternId AS INTEGER) FROM PatternsFts " +
                $"WHERE PatternsFts MATCH '{ftsQuery}' ORDER BY rank;";

            using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                ids.Add(reader.GetInt32(0));
        }
        finally
        {
            if (!wasOpen) await conn.CloseAsync();
        }

        return ids;
    }
}
