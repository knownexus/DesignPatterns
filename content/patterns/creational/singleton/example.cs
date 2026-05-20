// ====================================================
// RECOMMENDED: Let the DI container manage it
// ====================================================
services.AddSingleton<IConnectionPool, ConnectionPool>();

// ====================================================
// CLASSIC: Thread-safe via Lazy<T>
// ====================================================
public sealed class ConnectionPool
{
    private static readonly Lazy<ConnectionPool> _lazy =
        new(() => new ConnectionPool(), LazyThreadSafetyMode.ExecutionAndPublication);

    public static ConnectionPool Instance => _lazy.Value;

    private ConnectionPool() { /* expensive init */ }

    public IDbConnection Rent()   { /* ... */ return null!; }
    public void          Return(IDbConnection c) { /* ... */ }
}

// ====================================================
// CLASSIC: Double-checked locking (pre-Lazy<T> style)
// ====================================================
public sealed class AppLogger
{
    private static volatile AppLogger? _instance;
    private static readonly object     _lock = new();

    private AppLogger() { }

    public static AppLogger Instance
    {
        get
        {
            if (_instance is not null) return _instance;
            lock (_lock) { _instance ??= new AppLogger(); }
            return _instance;
        }
    }
}