// Marten setup (recommended)
builder.Services.AddMarten(opts =>
{
    opts.Connection(connectionString);
    opts.Events.AddEventType<AccountOpened>();
    opts.Events.AddEventType<MoneyDeposited>();
    opts.Events.AddEventType<MoneyWithdrawn>();
    
    // Inline projection — updated synchronously
    opts.Projections.Add<AccountSummaryProjection>(ProjectionLifecycle.Inline);
    
    // Async projection — updated in background
    opts.Projections.Add<AccountStatementProjection>(ProjectionLifecycle.Async);
}).UseLightweightSessions();