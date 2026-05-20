// ====================================================
// MEDIATR — Command dispatch
// ====================================================

// The command (request)
public sealed record CreateProductCommand(
    string Name, decimal Price, int Stock) : IRequest<Result<Guid>>;

// The handler — exactly one handler per command
public sealed class CreateProductHandler
    : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    private readonly AppDbContext _ctx;
    public CreateProductHandler(AppDbContext ctx) => _ctx = ctx;

    public async Task<Result<Guid>> Handle(CreateProductCommand cmd, CancellationToken ct)
    {
        var product = Product.Create(ProductId.New(), cmd.Name, cmd.Price, cmd.Stock);
        _ctx.Products.Add(product);
        await _ctx.SaveChangesAsync(ct);
        return Result.Success(product.Id.Value);
    }
}

// Controller — thin, just sends to mediator
[ApiController]
public sealed class ProductsController : ControllerBase
{
    private readonly ISender _sender;
    public ProductsController(ISender sender) => _sender = sender;

    [HttpPost]
    public async Task<IActionResult> Create(CreateProductCommand cmd, CancellationToken ct)
    {
        var result = await _sender.Send(cmd, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}

// ====================================================
// PIPELINE BEHAVIOURS — registered once, apply everywhere
// ====================================================

// Logging behaviour
public sealed class LoggingBehaviour<TReq, TRes>
    : IPipelineBehavior<TReq, TRes> where TReq : notnull
{
    private readonly ILogger<LoggingBehaviour<TReq, TRes>> _log;
    public LoggingBehaviour(ILogger<LoggingBehaviour<TReq, TRes>> log) => _log = log;

    public async Task<TRes> Handle(TReq req, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    {
        var name = typeof(TReq).Name;
        _log.LogInformation("--> {Name}", name);
        var sw  = Stopwatch.StartNew();
        var res = await next();
        _log.LogInformation("<-- {Name} ({Ms}ms)", name, sw.ElapsedMilliseconds);
        return res;
    }
}

// Validation behaviour
public sealed class ValidationBehaviour<TReq, TRes>
    : IPipelineBehavior<TReq, TRes> where TReq : notnull
{
    private readonly IEnumerable<IValidator<TReq>> _validators;
    public ValidationBehaviour(IEnumerable<IValidator<TReq>> v) => _validators = v;

    public async Task<TRes> Handle(TReq req, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    {
        if (!_validators.Any()) return await next();

        var failures = _validators
            .Select(v => v.Validate(req))
            .SelectMany(r => r.Errors)
            .Where(e => e is not null)
            .ToList();

        if (failures.Any()) throw new ValidationException(failures);
        return await next();
    }
}

// Registration — order matters!
services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CreateProductHandler).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehaviour<,>));
});