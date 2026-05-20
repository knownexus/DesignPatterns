// ====================================================
// STATE — Order state machine
// ====================================================
public interface IOrderState
{
    void AddLine(Order ctx, OrderLine line);
    void Submit(Order ctx);
    void Cancel(Order ctx);
    void Ship(Order ctx);
    string StateName { get; }
}

// Concrete states
public sealed class DraftState : IOrderState
{
    public string StateName => "Draft";

    public void AddLine(Order ctx, OrderLine line)
        => ctx.Lines.Add(line);

    public void Submit(Order ctx)
    {
        if (!ctx.Lines.Any()) throw new DomainException("Cannot submit an empty order");
        ctx.TransitionTo(new SubmittedState());
        ctx.Raise(new OrderSubmittedEvent(ctx.Id));
    }

    public void Cancel(Order ctx)
        => ctx.TransitionTo(new CancelledState());

    public void Ship(Order ctx)
        => throw new DomainException("Cannot ship a draft order");
}

public sealed class SubmittedState : IOrderState
{
    public string StateName => "Submitted";

    public void AddLine(Order ctx, OrderLine line)
        => throw new DomainException("Cannot modify a submitted order");

    public void Submit(Order ctx)
        => throw new DomainException("Order already submitted");

    public void Cancel(Order ctx)
        => ctx.TransitionTo(new CancelledState());

    public void Ship(Order ctx)
    {
        ctx.TransitionTo(new ShippedState());
        ctx.Raise(new OrderShippedEvent(ctx.Id));
    }
}

public sealed class ShippedState : IOrderState
{
    public string StateName => "Shipped";
    public void AddLine(Order ctx, OrderLine l) => throw new DomainException("Order shipped");
    public void Submit  (Order ctx)             => throw new DomainException("Order shipped");
    public void Cancel  (Order ctx)             => throw new DomainException("Cannot cancel shipped order");
    public void Ship    (Order ctx)             => throw new DomainException("Already shipped");
}

// The Order aggregate holds its state
public sealed class Order : AggregateRoot<OrderId>
{
    private IOrderState _state = new DraftState();
    public  List<OrderLine> Lines { get; } = [];
    public  string Status => _state.StateName;

    internal void TransitionTo(IOrderState newState) => _state = newState;

    public void AddLine(OrderLine line) => _state.AddLine(this, line);
    public void Submit()                => _state.Submit(this);
    public void Cancel()                => _state.Cancel(this);
    public void Ship()                  => _state.Ship(this);
}

// ====================================================
// STATELESS.NET — declarative state machine
// More powerful and readable for complex flows
// ====================================================
var sm = new StateMachine<OrderStatus, OrderTrigger>(OrderStatus.Draft);

sm.Configure(OrderStatus.Draft)
    .Permit(OrderTrigger.Submit, OrderStatus.Submitted)
    .Permit(OrderTrigger.Cancel, OrderStatus.Cancelled)
    .OnEntry(() => Console.WriteLine("Order created"));

sm.Configure(OrderStatus.Submitted)
    .Permit(OrderTrigger.Ship,   OrderStatus.Shipped)
    .Permit(OrderTrigger.Cancel, OrderStatus.Cancelled)
    .OnEntryAsync(async () => await SendConfirmationEmailAsync());

sm.Configure(OrderStatus.Shipped)
    .OnEntry(() => Console.WriteLine("Order shipped!"));

await sm.FireAsync(OrderTrigger.Submit);
await sm.FireAsync(OrderTrigger.Ship);