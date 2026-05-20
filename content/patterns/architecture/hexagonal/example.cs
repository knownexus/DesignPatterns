// ====================================================
// DRIVEN PORT — defined by the Application Core
// Core needs to store orders — it defines the contract
// ====================================================
public interface IOrderRepository            // DRIVEN PORT
{
    Task<Order?>       FindByIdAsync(OrderId id, CancellationToken ct = default);
    Task               SaveAsync(Order order, CancellationToken ct = default);
}

public interface INotificationSender        // DRIVEN PORT
{
    Task SendOrderConfirmationAsync(string email, OrderId orderId, CancellationToken ct = default);
}

// ====================================================
// DRIVING PORT — how external actors call the core
// ====================================================
public interface IOrderApplicationService   // DRIVING PORT
{
    Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken ct = default);
    Task           CancelOrderAsync(OrderId orderId, CancellationToken ct = default);
}

// ====================================================
// APPLICATION CORE — pure logic, no technology
// ====================================================
public sealed class OrderApplicationService : IOrderApplicationService
{
    private readonly IOrderRepository    _orders;       // driven port
    private readonly INotificationSender _notifications; // driven port

    public OrderApplicationService(
        IOrderRepository orders, INotificationSender notifications)
        => (_orders, _notifications) = (orders, notifications);

    public async Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest req, CancellationToken ct)
    {
        // Pure domain logic — no framework knowledge
        var order = Order.Create(OrderId.New(), req.CustomerId);
        foreach (var item in req.Items)
            order.AddLine(item.ProductId, item.Quantity, item.UnitPrice);
        order.Submit();

        await _orders.SaveAsync(order, ct);
        await _notifications.SendOrderConfirmationAsync(req.Email, order.Id, ct);

        return OrderDto.From(order);
    }

    public async Task CancelOrderAsync(OrderId orderId, CancellationToken ct)
    {
        var order = await _orders.FindByIdAsync(orderId, ct)
            ?? throw new NotFoundException($"Order {orderId} not found");
        order.Cancel();
        await _orders.SaveAsync(order, ct);
    }
}

// ====================================================
// DRIVEN ADAPTER — EF Core implementation
// Lives in Infrastructure, implements driven port
// ====================================================
public sealed class EfOrderRepository : IOrderRepository  // DRIVEN ADAPTER
{
    private readonly AppDbContext _ctx;
    public EfOrderRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Order?> FindByIdAsync(OrderId id, CancellationToken ct) =>
        _ctx.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task SaveAsync(Order order, CancellationToken ct)
    {
        _ctx.Orders.Update(order);
        await _ctx.SaveChangesAsync(ct);
    }
}

// ====================================================
// DRIVING ADAPTER — ASP.NET Core Controller
// Translates HTTP into application service calls
// ====================================================
[ApiController, Route("api/orders")]
public sealed class OrdersController : ControllerBase  // DRIVING ADAPTER
{
    private readonly IOrderApplicationService _app;
    public OrdersController(IOrderApplicationService app) => _app = app;

    [HttpPost]
    public async Task<IActionResult> Place(PlaceOrderRequest req, CancellationToken ct)
    {
        var dto = await _app.PlaceOrderAsync(req, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }
}

// ====================================================
// TEST ADAPTER — For unit testing the core
// No database, no HTTP, no external services
// ====================================================
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<OrderId, Order> _store = [];

    public Task<Order?> FindByIdAsync(OrderId id, CancellationToken ct) =>
        Task.FromResult(_store.TryGetValue(id, out var o) ? o : null);

    public Task SaveAsync(Order order, CancellationToken ct)
    {
        _store[order.Id] = order;
        return Task.CompletedTask;
    }
}

// Tests run in milliseconds — no DB setup needed!
[Fact]
public async Task PlaceOrder_WithValidRequest_SubmitsOrder()
{
    var repo    = new InMemoryOrderRepository();     // test adapter
    var mailer  = new FakeNotificationSender();      // test adapter
    var service = new OrderApplicationService(repo, mailer);

    var dto = await service.PlaceOrderAsync(ValidRequest(), CancellationToken.None);

    Assert.NotNull(dto);
    Assert.True(mailer.WasCalled);
}