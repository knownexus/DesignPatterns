// Minimal API with Carter — each module is a feature slice
public sealed class OrdersModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", PlaceOrder);
        app.MapGet("/api/orders/{id:guid}", GetOrder);
    }

    private static async Task<IResult> PlaceOrder(
        PlaceOrderCommand cmd, ISender sender, CancellationToken ct) =>
        Results.Created("/", await sender.Send(cmd, ct));

    private static async Task<IResult> GetOrder(
        Guid id, ISender sender, CancellationToken ct) =>
        await sender.Send(new GetOrderByIdQuery(id), ct) is { } result
            ? Results.Ok(result)
            : Results.NotFound();
}