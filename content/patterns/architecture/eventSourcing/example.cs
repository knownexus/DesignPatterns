// ====================================================
// DOMAIN EVENTS — append-only facts
// ====================================================
public abstract record DomainEvent
{
    public Guid     Id         { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record AccountOpened   (Guid AccountId, string Owner, decimal Opening) : DomainEvent;
public record MoneyDeposited  (Guid AccountId, decimal Amount, string Ref)    : DomainEvent;
public record MoneyWithdrawn  (Guid AccountId, decimal Amount, string Ref)    : DomainEvent;
public record AccountClosed   (Guid AccountId, string Reason)                 : DomainEvent;

// ====================================================
// AGGREGATE — reconstituted from events
// ====================================================
public sealed class BankAccount
{
    public  Guid    Id      { get; private set; }
    public  string  Owner   { get; private set; } = string.Empty;
    public  decimal Balance { get; private set; }
    public  bool    Closed  { get; private set; }
    public  int     Version { get; private set; }

    private readonly List<DomainEvent> _uncommitted = [];
    public IReadOnlyList<DomainEvent> UncommittedEvents => _uncommitted.AsReadOnly();

    private BankAccount() { }

    // Factory — create new account (produces events)
    public static BankAccount Open(Guid id, string owner, decimal opening)
    {
        if (opening < 0) throw new DomainException("Opening balance cannot be negative");
        var acct = new BankAccount();
        acct.Apply(new AccountOpened(id, owner, opening));
        return acct;
    }

    // Factory — load existing account from event history
    public static BankAccount Rehydrate(IEnumerable<DomainEvent> history)
    {
        var acct = new BankAccount();
        foreach (var evt in history) acct.When(evt);
        return acct;
    }

    public void Deposit(decimal amount, string reference)
    {
        if (Closed)  throw new DomainException("Account is closed");
        if (amount <= 0) throw new DomainException("Amount must be positive");
        Apply(new MoneyDeposited(Id, amount, reference));
    }

    public void Withdraw(decimal amount, string reference)
    {
        if (Closed)         throw new DomainException("Account is closed");
        if (amount <= 0)    throw new DomainException("Amount must be positive");
        if (Balance < amount) throw new DomainException("Insufficient funds");
        Apply(new MoneyWithdrawn(Id, amount, reference));
    }

    // Apply: emit event + update state
    private void Apply(DomainEvent evt)
    {
        When(evt);
        _uncommitted.Add(evt);
    }

    // When: pure state transition — no side effects
    private void When(DomainEvent evt)
    {
        Version++;
        switch (evt)
        {
            case AccountOpened   e: Id = e.AccountId; Owner = e.Owner; Balance = e.Opening; break;
            case MoneyDeposited  e: Balance += e.Amount; break;
            case MoneyWithdrawn  e: Balance -= e.Amount; break;
            case AccountClosed   _: Closed = true; break;
        }
    }

    public void ClearUncommittedEvents() => _uncommitted.Clear();
}

// ====================================================
// EVENT STORE — append-only persistence
// ====================================================
public interface IEventStore
{
    Task AppendAsync(Guid id, IReadOnlyList<DomainEvent> events,
        int expectedVersion, CancellationToken ct = default);

    Task<IReadOnlyList<DomainEvent>> ReadAsync(Guid id, CancellationToken ct = default);
}

public sealed class SqlEventStore : IEventStore
{
    private readonly AppDbContext _ctx;

    public async Task AppendAsync(Guid id, IReadOnlyList<DomainEvent> events,
        int expectedVersion, CancellationToken ct = default)
    {
        // Optimistic concurrency — ensure no one else appended
        var currentVersion = await _ctx.EventRecords
            .CountAsync(e => e.StreamId == id, ct);

        if (currentVersion != expectedVersion)
            throw new ConcurrencyException(id, expectedVersion, currentVersion);

        var records = events.Select((evt, i) => new EventRecord
        {
            Id        = evt.Id,
            StreamId  = id,
            Type      = evt.GetType().AssemblyQualifiedName!,
            Data      = JsonSerializer.Serialize(evt, evt.GetType()),
            Version   = expectedVersion + i + 1,
            Timestamp = evt.OccurredAt
        });

        _ctx.EventRecords.AddRange(records);
        await _ctx.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DomainEvent>> ReadAsync(Guid id, CancellationToken ct = default) =>
        (await _ctx.EventRecords
            .Where(e => e.StreamId == id)
            .OrderBy(e => e.Version)
            .ToListAsync(ct))
        .Select(r => (DomainEvent)JsonSerializer.Deserialize(r.Data, Type.GetType(r.Type)!)!)
        .ToList();
}