
using DesignPatterns.Infrastructure;
using DesignPatterns.Infrastructure.Seeding;
using DesignPatterns.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Services ────────────────────────────────────────────────────────────────

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddResponseCaching();
builder.Services.AddResponseCompression(opts => opts.EnableForHttps = true);

// Playground compiler — registered as scoped so each request gets a clean instance
builder.Services.AddScoped<CodeCompilerService>();

// ─── App ─────────────────────────────────────────────────────────────────────

var app = builder.Build();

// ── Seed database on startup ──────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

app.UseResponseCompression();

// ── Serve the built React SPA from wwwroot ────────────────────────────────────
app.UseDefaultFiles();
app.UseStaticFiles();

// ── API endpoints ──────────────────────────────────────────────────────────────
app.MapPatternEndpoints();
app.MapPlaygroundEndpoints();

// ── SPA fallback — any unknown route serves index.html ────────────────────────
app.MapFallbackToFile("index.html");

app.Run();
