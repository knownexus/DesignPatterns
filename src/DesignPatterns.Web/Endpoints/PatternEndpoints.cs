using DesignPatterns.Application.Queries;

namespace DesignPatterns.Web.Endpoints;

public static class PatternEndpoints
{
    public static WebApplication MapPatternEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api")
                     .WithGroupName("Patterns API");

        // GET /api/categories
        // Returns all categories + lightweight pattern list (for sidebar + initial render)
        api.MapGet("/categories", async (
            GetCategoriesQuery query,
            CancellationToken ct) =>
        {
            var result = await query.ExecuteAsync(ct);
            return Results.Ok(result);
        })
        .WithName("GetCategories")
        .WithDescription("All categories with lightweight pattern summaries for the sidebar.");

        // GET /api/patterns/{category}/{key}
        // Returns full pattern detail (code, diagram, concepts, etc.)
        api.MapGet("/patterns/{category}/{key}", async (
            string category,
            string key,
            GetPatternDetailQuery query,
            CancellationToken ct) =>
        {
            var result = await query.ExecuteAsync(category, key, ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetPattern")
        .WithDescription("Full detail for a single pattern.");

        // GET /api/search?q=...
        // Full-text search across all patterns
        api.MapGet("/search", async (
            string? q,
            SearchPatternsQuery query,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(q))
                return Results.Ok(Array.Empty<object>());

            var result = await query.ExecuteAsync(q, ct);
            return Results.Ok(result);
        })
        .WithName("SearchPatterns")
        .WithDescription("Full-text search across pattern titles, overviews, and tags.");

        // GET /api/health — for hosting platforms (Railway, Fly.io, etc.)
        api.MapGet("/health", () => Results.Ok(new
        {
            status = "healthy",
            timestamp = DateTimeOffset.UtcNow,
        }))
        .WithName("Health")
        .ExcludeFromDescription();

        return app;
    }
}
