// ====================================================
// SAGA STATE — persisted between steps
// ====================================================
public enum OrderSagaState
{
    Created, StockReserved, PaymentProcessed,
    Completed, CompensatingStock, Failed
}

public sealed class OrderSagaData
{
    public Guid             SagaId        { get; set; } = Guid.NewGuid();
    public Guid             OrderId       { get; set; }
    public Guid             CustomerId    { get; set; }
    public decimal          Total         { get; set; }
    public string?          ReservationId { get; set; }
    public string?          PaymentId     { get; set; }
    public OrderSagaState   State         { get; set; } = OrderSagaState.Created;
    public DateTime         StartedAt     { get; set; } = DateTime.UtcNow;
    public DateTime?        CompletedAt   { get; set; }
}

// ====================================================
// ORCHESTRATED SAGA (MassTransit example)
// ====================================================
public sealed class OrderSaga
    : MassTransitStateMachine<OrderSagaData>
{
    public State StockReserved      { get; private set; } = default!;
    public State PaymentProcessed   { get; private set; } = default!;
    public State Completed          { get; private set; } = default!;
    public State Failed             { get; private set; } = default!;

    public Event<OrderPlacedEvent>         OrderPlaced         { get; private set; } = default!;
    public Event<StockReservedEvent>       StockReserved_Event { get; private set; } = default!;
    public Event<StockReservationFailed>   StockFailed         { get; private set; } = default!;
    public Event<PaymentCompletedEvent>    PaymentCompleted    { get; private set; } = default!;
    public Event<PaymentFailedEvent>       PaymentFailed       { get; private set; } = default!;

    public OrderSaga()
    {
        InstanceState(x => x.State);

        // Step 1: Order placed -> reserve stock
        Initially(
            When(OrderPlaced)
                .Then(ctx => {
                    ctx.Saga.OrderId    = ctx.Message.OrderId;
                    ctx.Saga.CustomerId = ctx.Message.CustomerId;
                    ctx.Saga.Total      = ctx.Message.Total;
                })
                .Publish(ctx => new ReserveStockCommand(ctx.Saga.OrderId, ctx.Message.Items))
                .TransitionTo(StockReserved));

        // Step 2: Stock reserved -> process payment
        During(StockReserved,
            When(StockReserved_Event)
                .Then(ctx => ctx.Saga.ReservationId = ctx.Message.ReservationId)
                .Publish(ctx => new ProcessPaymentCommand(ctx.Saga.OrderId, ctx.Saga.Total))
                .TransitionTo(PaymentProcessed),

            When(StockFailed)
                .Then(ctx => ctx.Saga.State = OrderSagaState.Failed)
                .Publish(ctx => new OrderFailedEvent(ctx.Saga.OrderId, "Stock unavailable"))
                .Finalize());

        // Step 3: Payment done -> complete order
        During(PaymentProcessed,
            When(PaymentCompleted)
                .Then(ctx => {
                    ctx.Saga.PaymentId    = ctx.Message.TransactionId;
                    ctx.Saga.CompletedAt  = DateTime.UtcNow;
                })
                .Publish(ctx => new OrderCompletedEvent(ctx.Saga.OrderId))
                .TransitionTo(Completed)
                .Finalize(),

            When(PaymentFailed)
                // Compensate: release the stock reservation
                .Publish(ctx => new ReleaseStockCommand(ctx.Saga.ReservationId!))
                .Publish(ctx => new OrderFailedEvent(ctx.Saga.OrderId, "Payment failed"))
                .TransitionTo(Failed)
                .Finalize());
    }
}

// ====================================================
// CHOREOGRAPHY SAGA (simpler, manual implementation)
// ====================================================
// Each service handles events and emits its own events:

// InventoryService — listens for OrderPlaced, emits StockReserved
public sealed class ReserveStockOnOrderPlaced
    : INotificationHandler<OrderPlacedIntegrationEvent>
{
    private readonly IInventoryRepository _inventory;
    private readonly IPublisher           _publisher;

    public async Task Handle(OrderPlacedIntegrationEvent evt, CancellationToken ct)
    {
        var reservation = await _inventory.TryReserveAsync(evt.Items, ct);
        if (reservation.Success)
            await _publisher.Publish(new StockReservedEvent(evt.OrderId, reservation.Id), ct);
        else
            await _publisher.Publish(new StockReservationFailed(evt.OrderId, reservation.Reason), ct);
    }
}