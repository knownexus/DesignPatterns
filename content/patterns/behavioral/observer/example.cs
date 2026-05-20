// ====================================================
// OBSERVER via MediatR — domain event handling
// ====================================================

// The event (notification)
public record OrderSubmittedEvent(
    OrderId OrderId, CustomerId CustomerId, Money Total) : IDomainEvent;

// Observer 1 — send confirmation email
public sealed class SendOrderConfirmationHandler : INotificationHandler<OrderSubmittedEvent>
{
    private readonly IEmailService _email;
    public SendOrderConfirmationHandler(IEmailService email) => _email = email;

    public Task Handle(OrderSubmittedEvent evt, CancellationToken ct)
        => _email.SendOrderConfirmationAsync(evt.CustomerId, evt.OrderId, ct);
}

// Observer 2 — deduct inventory
public sealed class DeductInventoryHandler : INotificationHandler<OrderSubmittedEvent>
{
    private readonly IInventoryService _inventory;
    public DeductInventoryHandler(IInventoryService inventory) => _inventory = inventory;

    public Task Handle(OrderSubmittedEvent evt, CancellationToken ct)
        => _inventory.DeductForOrderAsync(evt.OrderId, ct);
}

// Observer 3 — update analytics
public sealed class TrackOrderAnalyticsHandler : INotificationHandler<OrderSubmittedEvent>
{
    private readonly IAnalytics _analytics;
    public TrackOrderAnalyticsHandler(IAnalytics analytics) => _analytics = analytics;

    public Task Handle(OrderSubmittedEvent evt, CancellationToken ct)
        => _analytics.TrackAsync("order_submitted", new { evt.Total, evt.CustomerId }, ct);
}

// MediatR dispatches to ALL registered handlers automatically

// ====================================================
// NATIVE IObservable<T> — Reactive Extensions style
// ====================================================
public sealed class StockPriceService : IObservable<StockPrice>
{
    private readonly List<IObserver<StockPrice>> _observers = [];

    public IDisposable Subscribe(IObserver<StockPrice> observer)
    {
        _observers.Add(observer);
        return new Subscription(_observers, observer);
    }

    public void Tick(string ticker, decimal price)
    {
        var update = new StockPrice(ticker, price, DateTime.UtcNow);
        foreach (var obs in _observers.ToList())
            obs.OnNext(update);
    }

    private sealed class Subscription : IDisposable
    {
        private readonly List<IObserver<StockPrice>> _list;
        private readonly IObserver<StockPrice>        _obs;
        public Subscription(List<IObserver<StockPrice>> list, IObserver<StockPrice> obs)
            => (_list, _obs) = (list, obs);
        public void Dispose() => _list.Remove(_obs);
    }
}