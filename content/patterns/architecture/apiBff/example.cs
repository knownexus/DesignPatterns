// ====================================================
// YARP — API Gateway configuration (appsettings.json)
// ====================================================
// appsettings.json:
// {
//   "ReverseProxy": {
//     "Routes": {
//       "orders-route": {
//         "ClusterId": "orders-cluster",
//         "Match": { "Path": "/api/orders/{**catch-all}" },
//         "Transforms": [{ "PathRemovePrefix": "/api" }]
//       }
//     },
//     "Clusters": {
//       "orders-cluster": {
//         "Destinations": {
//           "orders-1": { "Address": "http://order-service/" }
//         }
//       }
//     }
//   }
// }

// Program.cs — YARP Gateway
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(ctx =>
    {
        // Add correlation ID to all forwarded requests
        ctx.AddRequestTransform(async req =>
        {
            req.ProxyRequest.Headers.Add("X-Correlation-Id",
                Activity.Current?.Id ?? Guid.NewGuid().ToString());
            await ValueTask.CompletedTask;
        });
    });

// Rate limiting
builder.Services.AddRateLimiter(opt =>
{
    opt.AddFixedWindowLimiter("api-limit", o =>
    {
        o.PermitLimit  = 100;
        o.Window       = TimeSpan.FromMinutes(1);
        o.QueueLimit   = 10;
    });
});

// Auth at the gateway level
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapReverseProxy();
app.Run();

// ====================================================
// BFF — Web Backend for Frontend
// Aggregates multiple service calls into one response
// ====================================================
[ApiController, Route("api/bff")]
public sealed class OrderBffController : ControllerBase
{
    private readonly IOrderServiceClient     _orders;
    private readonly ICustomerServiceClient  _customers;
    private readonly IInventoryServiceClient _inventory;

    public OrderBffController(
        IOrderServiceClient orders,
        ICustomerServiceClient customers,
        IInventoryServiceClient inventory)
    {
        _orders    = orders;
        _customers = customers;
        _inventory = inventory;
    }

    // Single call returns data from 3 services — aggregated for the web UI
    [HttpGet("order-detail/{orderId}")]
    public async Task<ActionResult<OrderDetailPageModel>> GetOrderDetailPage(
        Guid orderId, CancellationToken ct)
    {
        // Fan out to multiple services in parallel
        var (order, customer, availability) = await (
            _orders.GetOrderAsync(orderId, ct),
            _customers.GetCustomerAsync(orderId, ct),
            _inventory.CheckAvailabilityAsync(orderId, ct)
        ).WhenAll();  // extension method on ValueTuple of Tasks

        if (order is null) return NotFound();

        // Shape the response specifically for the web UI's needs
        return Ok(new OrderDetailPageModel(
            OrderId:      order.Id,
            CustomerName: customer?.Name ?? "Unknown",
            Items:        order.Lines.Select(l => new OrderLineModel(
                              l.ProductName,
                              l.Quantity,
                              l.UnitPrice,
                              InStock: availability.Contains(l.ProductId))),
            Total:        order.Total,
            PlacedAt:     order.PlacedAt,
            CanCancel:    order.Status is "Draft" or "Submitted"
        ));
    }
}

// ====================================================
// TYPED HTTP CLIENTS — Service communication
// ====================================================
public sealed class OrderServiceClient : IOrderServiceClient
{
    private readonly HttpClient _http;
    public OrderServiceClient(HttpClient http) => _http = http;

    public async Task<OrderDto?> GetOrderAsync(Guid id, CancellationToken ct)
        => await _http.GetFromJsonAsync<OrderDto>($"api/orders/{id}", ct);
}

// Registration with Polly resilience
services.AddHttpClient<IOrderServiceClient, OrderServiceClient>(c =>
    c.BaseAddress = new Uri(config["Services:Orders"]!))
    .AddStandardResilienceHandler(); // Polly: retry, circuit breaker, timeout