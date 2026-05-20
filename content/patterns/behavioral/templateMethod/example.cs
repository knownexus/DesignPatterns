// ====================================================
// TEMPLATE METHOD — Data import pipeline
// ====================================================
public abstract class DataImporter<T>
{
    // Template method — the fixed algorithm skeleton
    public async Task<ImportResult> ImportAsync(Stream source, CancellationToken ct)
    {
        var raw      = await ReadDataAsync(source, ct);      // abstract
        var items    = await TransformDataAsync(raw, ct);    // abstract
        var valid    = await ValidateAsync(items, ct);       // virtual (hook)
        var count    = await PersistAsync(valid, ct);        // abstract
        await OnCompletedAsync(count, ct);                   // hook
        return new ImportResult(count, valid.Count - count);
    }

    protected abstract Task<string>       ReadDataAsync(Stream source, CancellationToken ct);
    protected abstract Task<IList<T>>     TransformDataAsync(string raw, CancellationToken ct);
    protected abstract Task<int>          PersistAsync(IList<T> items, CancellationToken ct);

    // Hooks — optional overrides with sensible defaults
    protected virtual Task<IList<T>> ValidateAsync(IList<T> items, CancellationToken ct)
        => Task.FromResult(items);  // Default: accept everything

    protected virtual Task OnCompletedAsync(int count, CancellationToken ct)
        => Task.CompletedTask;      // Default: do nothing
}

// Concrete: CSV product import
public sealed class CsvProductImporter : DataImporter<Product>
{
    private readonly AppDbContext _ctx;
    public CsvProductImporter(AppDbContext ctx) => _ctx = ctx;

    protected override Task<string> ReadDataAsync(Stream s, CancellationToken ct)
    {
        using var reader = new StreamReader(s);
        return reader.ReadToEndAsync(ct).AsTask();
    }

    protected override Task<IList<Product>> TransformDataAsync(string raw, CancellationToken ct)
    {
        var lines    = raw.Split('
').Skip(1); // skip header
        var products = lines
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Split(','))
            .Select(parts => Product.Create(ProductId.New(), parts[0], decimal.Parse(parts[1]), int.Parse(parts[2])))
            .ToList<Product>();
        return Task.FromResult<IList<Product>>(products);
    }

    protected override async Task<int> PersistAsync(IList<Product> items, CancellationToken ct)
    {
        _ctx.Products.AddRange(items);
        return await _ctx.SaveChangesAsync(ct);
    }

    // Override hook — validate price ranges
    protected override Task<IList<Product>> ValidateAsync(IList<Product> items, CancellationToken ct)
    {
        var valid = items.Where(p => p.Price > 0m && p.Price < 10_000m).ToList<Product>();
        return Task.FromResult<IList<Product>>(valid);
    }
}

// ====================================================
// FUNCTIONAL ALTERNATIVE — higher-order functions
// More flexible than inheritance in modern C#
// ====================================================
public sealed class DataImportPipeline<T>
{
    private readonly Func<Stream, CancellationToken, Task<string>>   _reader;
    private readonly Func<string, CancellationToken, Task<IList<T>>> _transformer;
    private readonly Func<IList<T>, CancellationToken, Task<int>>    _persister;

    public DataImportPipeline(
        Func<Stream, CancellationToken, Task<string>>   reader,
        Func<string, CancellationToken, Task<IList<T>>> transformer,
        Func<IList<T>, CancellationToken, Task<int>>    persister)
    {
        _reader      = reader;
        _transformer = transformer;
        _persister   = persister;
    }

    public async Task<int> RunAsync(Stream source, CancellationToken ct)
    {
        var raw   = await _reader(source, ct);
        var items = await _transformer(raw, ct);
        return await _persister(items, ct);
    }
}