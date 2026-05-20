// Component interface
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(ProductId id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default);
    void Add(Product p);
}

// Core implementation
public sealed class ProductRepository : IProductRepository
{
    private readonly AppDbContext _ctx;
    public ProductRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Product?> GetByIdAsync(ProductId id, CancellationToken ct)
        => _ctx.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct)
        => await _ctx.Products.ToListAsync(ct);

    public void Add(Product p) => _ctx.Products.Add(p);
}

// Caching decorator — wraps any IProductRepository
public sealed class CachedProductRepository : IProductRepository
{
    private readonly IProductRepository _inner;
    private readonly IMemoryCache       _cache;
    private static readonly TimeSpan    Ttl = TimeSpan.FromMinutes(5);

    public CachedProductRepository(IProductRepository inner, IMemoryCache cache)
        => (_inner, _cache) = (inner, cache);

    public async Task<Product?> GetByIdAsync(ProductId id, CancellationToken ct)
    {
        var key = $"product:{id}";
        if (_cache.TryGetValue(key, out Product? cached)) return cached;

        var product = await _inner.GetByIdAsync(id, ct);
        if (product is not null) _cache.Set(key, product, Ttl);
        return product;
    }

    public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct) => _inner.GetAllAsync(ct);
    public void Add(Product p) => _inner.Add(p); // Invalidate cache in real impl
}

// Logging decorator
public sealed class LoggedProductRepository : IProductRepository
{
    private readonly IProductRepository                   _inner;
    private readonly ILogger<LoggedProductRepository>     _log;

    public LoggedProductRepository(IProductRepository inner, ILogger<LoggedProductRepository> log)
        => (_inner, _log) = (inner, log);

    public async Task<Product?> GetByIdAsync(ProductId id, CancellationToken ct)
    {
        _log.LogDebug("Fetching product {Id}", id);
        var result = await _inner.GetByIdAsync(id, ct);
        _log.LogDebug("Product {Id} {Status}", id, result is null ? "not found" : "found");
        return result;
    }

    public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct) => _inner.GetAllAsync(ct);
    public void Add(Product p) { _log.LogDebug("Adding product"); _inner.Add(p); }
}

// ====================================================
// SCRUTOR — one-line DI decoration (recommended)
// ====================================================
services.AddScoped<IProductRepository, ProductRepository>();
services.Decorate<IProductRepository, LoggedProductRepository>();  // wraps above
services.Decorate<IProductRepository, CachedProductRepository>(); // wraps above
// Resolution order: Cached -> Logged -> Repository