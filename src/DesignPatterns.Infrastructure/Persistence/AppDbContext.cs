using DesignPatterns.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DesignPatterns.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category>    Categories { get; set; } = default!;
    public DbSet<Pattern>     Patterns   { get; set; } = default!;
    public DbSet<Tag>         Tags       { get; set; } = default!;
    public DbSet<Concept>     Concepts   { get; set; } = default!;
    public DbSet<Benefit>     Pros       { get; set; } = default!;
    public DbSet<Tradeoff>    Cons       { get; set; } = default!;
    public DbSet<NuGetPackage> Packages  { get; set; } = default!;
    public DbSet<SetupNote>   Notes      { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // ── Category ──────────────────────────────────────────────────────
        mb.Entity<Category>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Key).IsRequired().HasMaxLength(100);
            e.HasIndex(c => c.Key).IsUnique();
            e.Property(c => c.Label).IsRequired().HasMaxLength(100);
            e.Property(c => c.Icon).IsRequired().HasMaxLength(20);
            e.Property(c => c.Color).IsRequired().HasMaxLength(20);
            e.HasMany(c => c.Patterns)
             .WithOne(p => p.Category)
             .HasForeignKey(p => p.CategoryId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Pattern ───────────────────────────────────────────────────────
        mb.Entity<Pattern>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Key).IsRequired().HasMaxLength(100);
            e.HasIndex(p => new { p.CategoryKey, p.Key }).IsUnique();
            e.Property(p => p.CategoryKey).IsRequired().HasMaxLength(100);
            e.Property(p => p.Title).IsRequired().HasMaxLength(200);
            e.Property(p => p.Subtitle).IsRequired().HasMaxLength(500);
            e.Property(p => p.Overview).IsRequired();
            e.Property(p => p.Code).IsRequired();
            e.Property(p => p.WhenToUse).IsRequired();
            // Navigation
            e.HasMany(p => p.Tags).WithOne().HasForeignKey(t => t.PatternId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Concepts).WithOne().HasForeignKey(c => c.PatternId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Pros).WithOne().HasForeignKey(b => b.PatternId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Cons).WithOne().HasForeignKey(t => t.PatternId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Packages).WithOne().HasForeignKey(p => p.PatternId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Notes).WithOne().HasForeignKey(n => n.PatternId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Supporting entities ───────────────────────────────────────────
        mb.Entity<Tag>(e        => { e.HasKey(x => x.Id); e.Property(x => x.Name).IsRequired().HasMaxLength(100); });
        mb.Entity<Concept>(e    => { e.HasKey(x => x.Id); e.Property(x => x.Name).IsRequired().HasMaxLength(200); e.Property(x => x.Description).IsRequired(); });
        mb.Entity<Benefit>(e    => { e.HasKey(x => x.Id); e.Property(x => x.Text).IsRequired().HasMaxLength(500); });
        mb.Entity<Tradeoff>(e   => { e.HasKey(x => x.Id); e.Property(x => x.Text).IsRequired().HasMaxLength(500); });
        mb.Entity<NuGetPackage>(e => { e.HasKey(x => x.Id); e.Property(x => x.Name).IsRequired().HasMaxLength(200); e.Property(x => x.Command).IsRequired().HasMaxLength(300); });
        mb.Entity<SetupNote>(e  => { e.HasKey(x => x.Id); e.Property(x => x.Text).IsRequired(); });
    }

    /// <summary>
    /// Creates the FTS5 virtual table used for full-text search.
    /// Called once after migration, safe to call multiple times (uses IF NOT EXISTS).
    /// </summary>
    public async Task EnsureFtsTableAsync(CancellationToken ct = default)
    {
        await Database.ExecuteSqlRawAsync("""
                                          IF NOT EXISTS (SELECT * FROM sys.fulltext_catalogs WHERE name = 'PatternsCatalog')
                                          BEGIN
                                              CREATE FULLTEXT CATALOG PatternsCatalog AS DEFAULT;
                                          END;

                                          IF NOT EXISTS (
                                              SELECT * FROM sys.fulltext_indexes 
                                              WHERE object_id = OBJECT_ID('Patterns')
                                          )
                                          BEGIN
                                              CREATE FULLTEXT INDEX ON dbo.Patterns
                                              (
                                                  Title LANGUAGE 1033,
                                                  Subtitle LANGUAGE 1033,
                                                  Overview LANGUAGE 1033
                                              )
                                              KEY INDEX PK_Patterns
                                              ON PatternsCatalog
                                              WITH CHANGE_TRACKING AUTO;
                                          END;
                                          """, ct);
    }
}
