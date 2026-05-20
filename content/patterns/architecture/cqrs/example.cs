// ====================================================
// COMMAND — Write side
// ====================================================
public sealed record PlaceOrderCommand(
    Guid   CustomerId,
    Guid[] ProductIds,
    string ShippingAddress) : IRequest<Result<Guid>>;

// Validator — automatically run by pipeline
public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ProductIds).NotEmpty().WithMessage("Order must have at least one item");
        RuleFor(x => x.ShippingAddress).NotEmpty().MaximumLength(500);
    }
}

// Handler
public sealed class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Result<Guid>>
{
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork      _uow;

    public PlaceOrderHandler(IOrderRepository orders, IUnitOfWork uow)
        => (_orders, _uow) = (orders, uow);

    public async Task<Result<Guid>> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Create(OrderId.New(), CustomerId.From(cmd.CustomerId));
        // ... add lines, validate, etc.
        order.Submit();

        _orders.Add(order);
        await _uow.SaveChangesAsync(ct);

        return Result.Success(order.Id.Value);
    }
}

// ====================================================
// QUERY — Read side (fast path, no domain model)
// ====================================================
public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<Result<OrderDetailDto>>;

public sealed record OrderDetailDto(
    Guid     Id,
    string   CustomerName,
    string   Status,
    decimal  Total,
    string   Currency,
    DateTime PlacedAt,
    IReadOnlyList<OrderLineDto> Lines);

// Query handler uses Dapper directly — bypasses EF/domain
public sealed class GetOrderByIdHandler
    : IRequestHandler<GetOrderByIdQuery, Result<OrderDetailDto>>
{
    private readonly IDbConnection _db;
    public GetOrderByIdHandler(IDbConnection db) => _db = db;

    public async Task<Result<OrderDetailDto>> Handle(
        GetOrderByIdQuery qry, CancellationToken ct)
    {
        const string sql = @"
            SELECT o.Id, c.Name AS CustomerName, o.Status,
                   o.TotalAmount AS Total, o.Currency, o.PlacedAt
            FROM   Orders o
            JOIN   Customers c ON c.Id = o.CustomerId
            WHERE  o.Id = @OrderId";

        var dto = await _db.QueryFirstOrDefaultAsync<OrderDetailDto>(
            sql, new { qry.OrderId });

        return dto is null
            ? Result.Failure<OrderDetailDto>("Order not found")
            : Result.Success(dto);
    }
}

// ====================================================
// PIPELINE BEHAVIOURS — Cross-cutting concerns
// ====================================================

// 1. Logging — wraps every request
public sealed class LoggingBehaviour<TReq, TRes>
    : IPipelineBehavior<TReq, TRes> where TReq : notnull
{
    private readonly ILogger<LoggingBehaviour<TReq, TRes>> _log;
    public LoggingBehaviour(ILogger<LoggingBehaviour<TReq, TRes>> log) => _log = log;

    public async Task<TRes> Handle(
        TReq req, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    {
        _log.LogInformation("Handling {Name}", typeof(TReq).Name);
        var sw  = Stopwatch.StartNew();
        var res = await next();
        _log.LogInformation("Handled {Name} in {Ms}ms", typeof(TReq).Name, sw.ElapsedMilliseconds);
        return res;
    }
}

// 2. Validation — runs FluentValidation before the handler
public sealed class ValidationBehaviour<TReq, TRes>
    : IPipelineBehavior<TReq, TRes> where TReq : notnull
{
    private readonly IEnumerable<IValidator<TReq>> _validators;
    public ValidationBehaviour(IEnumerable<IValidator<TReq>> v) => _validators = v;

    public async Task<TRes> Handle(
        TReq req, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    {
        var failures = _validators
            .Select(v => v.Validate(req))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Any()) throw new ValidationException(failures);
        return await next();
    }
}

// ====================================================
// REGISTRATION
// ====================================================
services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(PlaceOrderHandler).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehaviour<,>));
});