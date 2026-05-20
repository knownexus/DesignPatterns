using DesignPatterns.Application.Queries;
using DesignPatterns.Domain.Repositories;
using DesignPatterns.Infrastructure.Persistence;
using DesignPatterns.Infrastructure.Persistence.Repositories;
using DesignPatterns.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DesignPatterns.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration          config)
    {
        // ── SQL ────────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        // ── Repositories ──────────────────────────────────────────────────
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IPatternRepository,  PatternRepository>();

        // ── Application queries ───────────────────────────────────────────
        services.AddScoped<GetCategoriesQuery>();
        services.AddScoped<GetPatternDetailQuery>();
        services.AddScoped<SearchPatternsQuery>();

        // ── Seeding ───────────────────────────────────────────────────────
        services.AddScoped<DatabaseSeeder>();
        services.AddSingleton<ContentLoader>(sp =>
        {
            // content/ is relative to the working directory.
            // In production (Docker), mount the content/ volume at /app/content.
            var contentRoot = config["Content:Path"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "content");
            return new ContentLoader(contentRoot);
        });

        return services;
    }
}
