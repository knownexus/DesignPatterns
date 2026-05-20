// ====================================================
// UNIT OF WORK INTERFACE
// ====================================================
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// ====================================================
// EF CORE IMPLEMENTATION — DbContext is already a UoW
// ====================================================
public sealed class AppDbContext : DbContext, IUnitOfWork
{
    private readonly IPublisher _publisher; // For domain events

    public AppDbContext(DbContextOptions<AppDbContext> opts, IPublisher publisher)
        : base(opts) => _publisher = publisher;

    public DbSet<Order>    Orders    => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();

    // Override SaveChanges to dispatch domain events after commit
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Collect all domain events BEFORE saving
        var events = ChangeTracker
            .Entries<AggregateRoot>()
            .SelectMany(e =>
            {
                var evts = e.Entity.DomainEvents.ToList();
                e.Entity.ClearDomainEvents();
                return evts;
            })
            .ToList();

        var result = await base.SaveChangesAsync(ct);

        // Dispatch AFTER successful save — guarantees events only fire if data was persisted
        foreach (var evt in events)
            await _publisher.Publish(evt, ct);

        return result;
    }
}

// ====================================================
// TRANSACTION BEHAVIOUR — MediatR pipeline integration
// Wraps command handlers in a DB transaction
// ====================================================
public sealed class TransactionBehaviour<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICommand  // Only apply to commands, not queries
{
    private readonly AppDbContext _ctx;
    private readonly ILogger<TransactionBehaviour<TRequest, TResponse>> _log;

    public TransactionBehaviour(AppDbContext ctx,
        ILogger<TransactionBehaviour<TRequest, TResponse>> log)
        => (_ctx, _log) = (ctx, log);

    public async Task<TResponse> Handle(
        TRequest req, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        // Queries don't need transactions
        if (typeof(TRequest).GetInterfaces().Any(i => i.Name == nameof(IQuery)))
            return await next();

        await using var transaction = await _ctx.Database.BeginTransactionAsync(ct);
        try
        {
            _log.LogDebug("Beginning transaction for {Command}", typeof(TRequest).Name);
            var response = await next();
            await transaction.CommitAsync(ct);
            _log.LogDebug("Committed transaction for {Command}", typeof(TRequest).Name);
            return response;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}

// ====================================================
// USAGE — in a command handler
// ====================================================
public sealed class TransferFundsHandler : IRequestHandler<TransferFundsCommand, Result>
{
    private readonly IAccountRepository _accounts;
    private readonly IUnitOfWork        _uow;     // injected as IUnitOfWork

    public TransferFundsHandler(IAccountRepository accounts, IUnitOfWork uow)
        => (_accounts, _uow) = (accounts, uow);

    public async Task<Result> Handle(TransferFundsCommand cmd, CancellationToken ct)
    {
        var source = await _accounts.GetByIdAsync(cmd.SourceId, ct)
            ?? return Result.Failure("Source account not found");

        var destination = await _accounts.GetByIdAsync(cmd.DestinationId, ct)
            ?? return Result.Failure("Destination account not found");

        source.Debit(cmd.Amount);          // domain logic
        destination.Credit(cmd.Amount);    // domain logic

        // Both changes committed atomically — or neither
        await _uow.SaveChangesAsync(ct);

        return Result.Success();
    }
}