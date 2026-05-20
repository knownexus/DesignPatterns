// ====================================================
// LAZY (VIRTUAL) PROXY — defer expensive creation
// ====================================================
public sealed class LazyReportService : IReportService
{
    private readonly Lazy<RealReportService> _lazy;

    public LazyReportService(IServiceProvider sp)
        => _lazy = new Lazy<RealReportService>(
            () => sp.GetRequiredService<RealReportService>());

    public Task<Report> GenerateAsync(ReportRequest req, CancellationToken ct)
        => _lazy.Value.GenerateAsync(req, ct);  // Created on first call
}

// ====================================================
// PROTECTION PROXY — authorisation before delegation
// ====================================================
public sealed class AuthorisedReportService : IReportService
{
    private readonly IReportService    _inner;
    private readonly ICurrentUser      _currentUser;
    private readonly IAuthorizationService _authz;

    public AuthorisedReportService(IReportService inner,
        ICurrentUser currentUser, IAuthorizationService authz)
    {
        _inner       = inner;
        _currentUser = currentUser;
        _authz       = authz;
    }

    public async Task<Report> GenerateAsync(ReportRequest req, CancellationToken ct)
    {
        var authResult = await _authz.AuthorizeAsync(
            _currentUser.Principal, req, "CanGenerateReports");

        if (!authResult.Succeeded)
            throw new UnauthorizedAccessException(
                $"User lacks permission to generate {req.ReportType} reports");

        return await _inner.GenerateAsync(req, ct);
    }
}

// ====================================================
// CACHING PROXY — memoisation via proxy
// ====================================================
public sealed class CachingExchangeRateService : IExchangeRateService
{
    private readonly IExchangeRateService      _inner;
    private readonly IMemoryCache              _cache;
    private static readonly TimeSpan           Ttl = TimeSpan.FromMinutes(15);

    public CachingExchangeRateService(IExchangeRateService inner, IMemoryCache cache)
        => (_inner, _cache) = (inner, cache);

    public async Task<decimal> GetRateAsync(
        string from, string to, CancellationToken ct)
    {
        var key = $"fx:{from}:{to}";
        if (_cache.TryGetValue(key, out decimal cached)) return cached;

        var rate = await _inner.GetRateAsync(from, to, ct);
        _cache.Set(key, rate, Ttl);
        return rate;
    }
}

// ====================================================
// CASTLE DYNAMICPROXY — runtime proxy generation
// Intercept any interface method without subclassing
// ====================================================
public sealed class LoggingInterceptor : IInterceptor
{
    private readonly ILogger _log;
    public LoggingInterceptor(ILogger<LoggingInterceptor> log) => _log = log;

    public void Intercept(IInvocation invocation)
    {
        _log.LogDebug("Calling {Method}", invocation.Method.Name);
        invocation.Proceed();
        _log.LogDebug("Completed {Method}", invocation.Method.Name);
    }
}

// Register with Castle Windsor / Autofac AOP:
// builder.RegisterType<MyService>().As<IMyService>().EnableInterfaceInterceptors();