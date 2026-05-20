// ====================================================
// VERTICAL SLICE — PlaceOrder feature
// Everything in ONE folder: Features/Orders/PlaceOrder/
// ====================================================

// PlaceOrderCommand.cs — the request
public sealed record PlaceOrderCommand(
    Guid   CustomerId,
    string ShippingAddress,
    IReadOnlyList<OrderLineRequest> Lines) : IRequest<PlaceOrderResponse>;

public sealed record OrderLineRequest(Guid ProductId, int Quantity, decimal UnitPrice);
public sealed record PlaceOrderResponse(Guid OrderId, decimal Total, string Status);

// PlaceOrderValidator.cs — validation rules
public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ShippingAddress).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one item required");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThan(0);
        });
    }
}

// PlaceOrderHandler.cs — ALL logic for this use case
public sealed class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, PlaceOrderResponse>
{
    private readonly AppDbContext _ctx;  // Direct DbContext — no IRepository abstraction needed!
    private readonly IPublisher   _pub;

    public PlaceOrderHandler(AppDbContext ctx, IPublisher pub)
        => (_ctx, _pub) = (ctx, pub);

    public async Task<PlaceOrderResponse> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Domain logic still in aggregate
        var order = Order.Create(OrderId.New(), CustomerId.From(cmd.CustomerId));
        foreach (var line in cmd.Lines)
            order.AddLine(ProductId.From(line.ProductId), line.Quantity,
                new Money(line.UnitPrice, "GBP"));
        order.Submit();

        // Persistence — direct DbContext usage
        _ctx.Orders.Add(order);
        await _ctx.SaveChangesAsync(ct);

        return new PlaceOrderResponse(order.Id.Value, order.Total.Amount, order.Status.ToString());
    }
}

// ====================================================
// VERTICAL SLICE — GetOrderById (read, no domain)
// Features/Orders/GetOrderById/
// ====================================================
public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDetailResponse?>;

public sealed record OrderDetailResponse(
    Guid   OrderId,
    string CustomerName,
    string Status,
    decimal Total,
    IReadOnlyList<string> Items,
    DateTime PlacedAt);

public sealed class GetOrderByIdHandler
    : IRequestHandler<GetOrderByIdQuery, OrderDetailResponse?>
{
    private readonly AppDbContext _ctx;
    public GetOrderByIdHandler(AppDbContext ctx) => _ctx = ctx;

    public async Task<OrderDetailResponse?> Handle(
        GetOrderByIdQuery qry, CancellationToken ct)
    {
        // Reads can bypass the domain entirely
        return await _ctx.Orders
            .AsNoTracking()
            .Where(o => o.Id == OrderId.From(qry.OrderId))
            .Select(o => new OrderDetailResponse(
                o.Id.Value,
                o.Customer.Name,
                o.Status.ToString(),
                o.Total.Amount,
                o.Lines.Select(l => l.ProductName).ToList(),
                o.PlacedAt))
            .FirstOrDefaultAsync(ct);
    }
}

// ====================================================
// ENDPOINT — minimal, delegates to MediatR
// ====================================================
app.MapPost("/api/orders",
    async (PlaceOrderCommand cmd, ISender sender, CancellationToken ct) =>
    {
        var result = await sender.Send(cmd, ct);
        return Results.Created($"/api/orders/{result.OrderId}", result);
    });