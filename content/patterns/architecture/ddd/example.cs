// ====================================================
// VALUE OBJECT — Immutable, structural equality
// ====================================================
public abstract class ValueObject
{
    protected abstract IEnumerable<object> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType()) return false;
        return GetEqualityComponents()
            .SequenceEqual(((ValueObject)obj).GetEqualityComponents());
    }

    public override int GetHashCode() =>
        GetEqualityComponents()
            .Aggregate(1, (h, o) => HashCode.Combine(h, o?.GetHashCode() ?? 0));
}

public sealed class Money : ValueObject
{
    public decimal Amount   { get; }
    public string  Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0) throw new ArgumentException("Cannot be negative");
        Amount   = amount;
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
    }

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException("Currency mismatch");
        return new Money(Amount + other.Amount, Currency);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

// ====================================================
// ENTITY — Identity-based equality
// ====================================================
public abstract class Entity<TId>
{
    public TId Id { get; protected set; } = default!;

    public override bool Equals(object? obj) =>
        obj is Entity<TId> e &&
        EqualityComparer<TId>.Default.Equals(Id, e.Id) &&
        GetType() == e.GetType();

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}

// ====================================================
// AGGREGATE ROOT — Owns domain events
// ====================================================
public abstract class AggregateRoot<TId> : Entity<TId>
{
    private readonly List<IDomainEvent> _events = [];
    public  IReadOnlyList<IDomainEvent> DomainEvents => _events.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _events.Add(domainEvent);
    public    void ClearDomainEvents()             => _events.Clear();
}

// ====================================================
// DOMAIN AGGREGATE — Order
// ====================================================
public sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];
    private          OrderStatus     _status;

    public CustomerId            CustomerId { get; private set; } = default!;
    public IReadOnlyList<OrderLine> Lines  => _lines.AsReadOnly();
    public Money Total => _lines.Aggregate(
        new Money(0, "GBP"), (sum, l) => sum.Add(l.LineTotal));

    private Order() { }  // EF Core

    public static Order Create(OrderId id, CustomerId customerId)
    {
        var order = new Order
        {
            Id         = id,
            CustomerId = customerId,
            _status    = OrderStatus.Draft
        };
        order.Raise(new OrderCreatedEvent(id, customerId));
        return order;
    }

    public void AddLine(ProductId productId, int qty, Money unitPrice)
    {
        if (_status != OrderStatus.Draft)
            throw new DomainException("Cannot modify a submitted order");

        if (qty <= 0)
            throw new DomainException("Quantity must be positive");

        var existing = _lines.FirstOrDefault(l => l.ProductId == productId);
        if (existing is not null) existing.IncreaseQuantity(qty);
        else                      _lines.Add(OrderLine.Create(productId, qty, unitPrice));
    }

    public void Submit()
    {
        if (!_lines.Any())
            throw new DomainException("Cannot submit an empty order");

        _status = OrderStatus.Submitted;
        Raise(new OrderSubmittedEvent(Id, CustomerId, Total));
    }
}

// ====================================================
// DOMAIN EVENTS — Past-tense, immutable facts
// ====================================================
public record OrderSubmittedEvent(
    OrderId    OrderId,
    CustomerId CustomerId,
    Money      Total) : IDomainEvent
{
    public Guid     EventId     { get; } = Guid.NewGuid();
    public DateTime OccurredAt  { get; } = DateTime.UtcNow;
}

// ====================================================
// REPOSITORY INTERFACE — Lives in Domain layer!
// ====================================================
public interface IOrderRepository
{
    Task<Order?>           GetByIdAsync(OrderId id, CancellationToken ct = default);
    Task<IList<Order>>     GetByCustomerAsync(CustomerId id, CancellationToken ct = default);
    void Add   (Order order);
    void Update(Order order);
    void Remove(Order order);
}