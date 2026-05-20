// Register DbContext as Unit of Work
services.AddDbContext<AppDbContext>(opts =>
    opts.UseSqlServer(connectionString));

// Register the abstraction — handlers depend on IUnitOfWork only
services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

// Pipeline: transaction wraps every command
services.AddMediatR(cfg => {
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehaviour<,>));
});