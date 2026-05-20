// Resilience pipeline (.NET 8)
services.AddHttpClient<IOrderServiceClient, OrderServiceClient>()
    .AddStandardResilienceHandler(opt =>
    {
        opt.Retry.MaxRetryAttempts   = 3;
        opt.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        opt.TotalRequestTimeout.Timeout    = TimeSpan.FromSeconds(5);
    });