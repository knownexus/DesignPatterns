// MassTransit Saga registration
services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderSaga, OrderSagaData>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.AddDbContext<DbContext, SagaDbContext>((p, b) =>
                b.UseSqlServer(connectionString));
        });

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host("rabbitmq://localhost");
        cfg.ConfigureEndpoints(ctx);
    });
});