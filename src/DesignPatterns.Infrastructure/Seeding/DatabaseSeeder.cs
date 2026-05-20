using DesignPatterns.Domain.Entities;
using DesignPatterns.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DesignPatterns.Infrastructure.Seeding;

/// <summary>
/// On first startup (or when the DB is empty), seeds all data from the content/ directory.
/// On subsequent startups, does nothing — the SQLite file persists.
///
/// To force a re-seed: delete the .db file and restart.
/// To add a new pattern: add its files to content/ and re-seed.
/// </summary>
public sealed class DatabaseSeeder(
    AppDbContext       db,
    ContentLoader      loader,
    ILogger<DatabaseSeeder> log)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        // Apply any pending EF migrations
        await db.Database.MigrateAsync(ct);

        // Ensure the FTS5 virtual table exists (safe to call repeatedly)
        await db.EnsureFtsTableAsync(ct);

        // Skip seeding if data already present
        if (await db.Categories.AnyAsync(ct))
        {
            log.LogInformation("Database already seeded — skipping");
            return;
        }

        log.LogInformation("Seeding database from content/ directory...");

        var categorySeed = loader.LoadCategories();
        var patternSeeds = loader.LoadPatterns();

        log.LogInformation("Found {CatCount} categories and {PatCount} patterns",
            categorySeed.Count, patternSeeds.Count);

        // ── 1. Insert categories ──────────────────────────────────────────
        var categoryMap = new Dictionary<string, Category>();
        foreach (var cs in categorySeed)
        {
            var cat = Category.Create(cs.Key, cs.Label, cs.Icon, cs.Color, cs.Order);
            db.Categories.Add(cat);
            categoryMap[cs.Key] = cat;
        }
        await db.SaveChangesAsync(ct);  // get IDs

        // ── 2. Insert patterns + related data ─────────────────────────────
        foreach (var ps in patternSeeds)
        {
            if (!categoryMap.TryGetValue(ps.CategoryKey, out var category))
            {
                log.LogWarning("Pattern '{Key}' references unknown category '{Cat}' — skipping",
                    ps.Key, ps.CategoryKey);
                continue;
            }

            var pattern = Pattern.Create(
                key:           ps.Key,
                categoryKey:   ps.CategoryKey,
                categoryId:    category.Id,
                title:         ps.Title,
                subtitle:      ps.Subtitle,
                order:         ps.Order,
                overview:      ps.Overview,
                diagram:       ps.Diagram,
                code:          ps.Code,
                configExample: ps.ConfigExample,
                whenToUse:     ps.WhenToUse);

            db.Patterns.Add(pattern);
            await db.SaveChangesAsync(ct);  // get pattern ID

            // Tags
            foreach (var tag in ps.Tags)
                pattern.AddTag(Tag.Create(pattern.Id, tag));

            // Concepts
            for (var i = 0; i < ps.Concepts.Count; i++)
                pattern.AddConcept(Concept.Create(pattern.Id, ps.Concepts[i].Name, ps.Concepts[i].Desc, i));

            // Pros
            for (var i = 0; i < ps.Pros.Count; i++)
                pattern.AddPro(Benefit.Create(pattern.Id, ps.Pros[i], i));

            // Cons
            for (var i = 0; i < ps.Cons.Count; i++)
                pattern.AddCon(Tradeoff.Create(pattern.Id, ps.Cons[i], i));

            // NuGet packages
            for (var i = 0; i < ps.Packages.Count; i++)
                pattern.AddPackage(NuGetPackage.Create(pattern.Id, ps.Packages[i].Name, ps.Packages[i].Desc, ps.Packages[i].Cmd, i));

            // Setup notes
            for (var i = 0; i < ps.Notes.Count; i++)
                pattern.AddNote(SetupNote.Create(pattern.Id, ps.Notes[i], i));
        }

        await db.SaveChangesAsync(ct);


        log.LogInformation("Seeding complete. {PatCount} patterns indexed.", patternSeeds.Count);
    }
}
