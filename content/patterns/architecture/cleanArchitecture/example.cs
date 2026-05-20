// ====================================================
// DOMAIN — zero dependencies, pure business rules
// ====================================================

// Domain/Entities/Customer.cs
public sealed class Customer : AggregateRoot<CustomerId>
{
    public string       Name   { get; private set; } = default!;
    public Email        Email  { get; private set; } = default!;
    public CustomerTier Tier   { get; private set; }

    private Customer() { }

    public static Customer Register(CustomerId id, string name, Email email)
    {
        var c = new Customer { Id = id, Name = name, Email = email, Tier = CustomerTier.Standard };
        c.Raise(new CustomerRegisteredEvent(id, email));
        return c;
    }
}

// Domain/Repositories/ICustomerRepository.cs — interface in DOMAIN
public interface ICustomerRepository
{
    Task<Customer?>  GetByIdAsync(CustomerId id, CancellationToken ct = default);
    Task<bool>       ExistsByEmailAsync(Email email, CancellationToken ct = default);
    void Add(Customer customer);
}

// ====================================================
// APPLICATION — orchestrates domain, no framework deps
// ====================================================

// Application/Customers/Register/RegisterCustomerCommand.cs
public sealed record RegisterCustomerCommand(string Name, string Email)
    : IRequest<Result<Guid>>;

// Application/Customers/Register/RegisterCustomerHandler.cs
public sealed class RegisterCustomerHandler
    : IRequestHandler<RegisterCustomerCommand, Result<Guid>>
{
    private readonly ICustomerRepository _repo;
    private readonly IUnitOfWork         _uow;

    public RegisterCustomerHandler(ICustomerRepository repo, IUnitOfWork uow)
        => (_repo, _uow) = (repo, uow);

    public async Task<Result<Guid>> Handle(
        RegisterCustomerCommand cmd, CancellationToken ct)
    {
        var emailResult = Email.Create(cmd.Email);
        if (emailResult.IsFailure)
            return Result.Failure<Guid>(emailResult.Error);

        if (await _repo.ExistsByEmailAsync(emailResult.Value, ct))
            return Result.Failure<Guid>("Email already registered");

        var customer = Customer.Register(
            CustomerId.New(), cmd.Name, emailResult.Value);

        _repo.Add(customer);
        await _uow.SaveChangesAsync(ct);

        return Result.Success(customer.Id.Value);
    }
}

// Application abstractions (implemented in Infrastructure)
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// ====================================================
// INFRASTRUCTURE — implements interfaces from Application
// ====================================================

// Infrastructure/Persistence/CustomerRepository.cs
public sealed class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _ctx;
    public CustomerRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Customer?> GetByIdAsync(CustomerId id, CancellationToken ct) =>
        _ctx.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct) =>
        _ctx.Customers.AnyAsync(c => c.Email == email, ct);

    public void Add(Customer c) => _ctx.Customers.Add(c);
}

// Infrastructure/Persistence/UnitOfWork.cs
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _ctx;
    public UnitOfWork(AppDbContext ctx) => _ctx = ctx;
    public Task<int> SaveChangesAsync(CancellationToken ct) => _ctx.SaveChangesAsync(ct);
}

// ====================================================
// WEB — thin, just wires HTTP to Application
// ====================================================

// Web/Endpoints/CustomerEndpoints.cs
app.MapPost("/api/customers", async (
    RegisterCustomerRequest req, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new RegisterCustomerCommand(req.Name, req.Email), ct);
    return result.IsSuccess
        ? Results.Created($"/api/customers/{result.Value}", new { id = result.Value })
        : Results.Problem(result.Error);
});

// ====================================================
// DEPENDENCY INJECTION — Infrastructure/DI/
// ====================================================
public static IServiceCollection AddDomain(this IServiceCollection services)
    => services; // Domain has no DI registrations

public static IServiceCollection AddApplication(this IServiceCollection services)
{
    services.AddMediatR(cfg =>
        cfg.RegisterServicesFromAssembly(typeof(RegisterCustomerHandler).Assembly));
    services.AddValidatorsFromAssembly(typeof(RegisterCustomerHandler).Assembly);
    return services;
}

public static IServiceCollection AddInfrastructure(
    this IServiceCollection services, IConfiguration config)
{
    services.AddDbContext<AppDbContext>(opt =>
        opt.UseSqlServer(config.GetConnectionString("Default")));
    services.AddScoped<ICustomerRepository, CustomerRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    return services;
}