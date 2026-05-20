// ====================================================
// OUTBOX MESSAGE — persisted alongside domain data
// ====================================================
public sealed class OutboxMessage
{
    public Guid      Id             { get; init; } = Guid.NewGuid();
    public string    Type           { get; init; } = string.Empty; // Full type name
    public string    Content        { get; init; } = string.Empty; // JSON
    public DateTime  CreatedAtUtc   { get; init; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    public string?   Error          { get; set; }
    public int       RetryCount     { get; set; }
}

// ====================================================
// EF CORE INTERCEPTOR — Auto-captures domain events
// Fired before every SaveChanges call
// ====================================================
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct = default)
    {
        if (eventData.Context is not AppDbContext ctx)
            return await base.SavingChangesAsync(eventData, result, ct);

        // Grab all domain events from tracked aggregates
        var messages = ctx.ChangeTracker
            .Entries<AggregateRoot>()
            .SelectMany(e =>
            {
                var events = e.Entity.DomainEvents.ToList();
                e.Entity.ClearDomainEvents();
                return events;
            })
            .Select(e => new OutboxMessage
            {
                Type    = e.GetType().AssemblyQualifiedName!,
                Content = JsonSerializer.Serialize(e, e.GetType())
            })
            .ToList();

        if (messages.Any())
            ctx.Set<OutboxMessage>().AddRange(messages);

        return await base.SavingChangesAsync(eventData, result, ct);
    }
}

// ====================================================
// OUTBOX PROCESSOR — Quartz.NET background job
// ====================================================
[DisallowConcurrentExecution]  // Only one instance runs at a time
public sealed class ProcessOutboxJob : IJob
{
    private readonly AppDbContext _ctx;
    private readonly IPublisher   _publisher; // MediatR or MassTransit
    private readonly ILogger<ProcessOutboxJob> _log;

    public ProcessOutboxJob(AppDbContext ctx, IPublisher publisher,
        ILogger<ProcessOutboxJob> log)
        => (_ctx, _publisher, _log) = (ctx, publisher, log);

    public async Task Execute(IJobExecutionContext context)
    {
        var messages = await _ctx.Set<OutboxMessage>()
            .Where(m => m.ProcessedAtUtc == null && m.RetryCount < 5)
            .OrderBy(m => m.CreatedAtUtc)
            .Take(20)
            .ToListAsync(context.CancellationToken);

        foreach (var msg in messages)
        {
            try
            {
                var type  = Type.GetType(msg.Type)!;
                var evt   = (IDomainEvent)JsonSerializer.Deserialize(msg.Content, type)!;
                await _publisher.Publish(evt, context.CancellationToken);
                msg.ProcessedAtUtc = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.Error = ex.Message;
                _log.LogError(ex, "Outbox message {Id} failed (attempt {N})", msg.Id, msg.RetryCount);
            }
        }

        await _ctx.SaveChangesAsync(context.CancellationToken);
    }
}

// ====================================================
// IDEMPOTENT CONSUMER — Inbox pattern via decorator
// ====================================================
public sealed class IdempotentHandler<TEvent>
    : INotificationHandler<TEvent> where TEvent : IDomainEvent
{
    private readonly INotificationHandler<TEvent> _inner;
    private readonly AppDbContext _ctx;

    public IdempotentHandler(INotificationHandler<TEvent> inner, AppDbContext ctx)
        => (_inner, _ctx) = (inner, ctx);

    public async Task Handle(TEvent evt, CancellationToken ct)
    {
        var key      = $"{_inner.GetType().Name}:{evt.EventId}";
        var processed = await _ctx.Set<ProcessedEvent>()
            .AnyAsync(e => e.Key == key, ct);

        if (processed) return; // Already handled — skip

        await _inner.Handle(evt, ct);

        _ctx.Set<ProcessedEvent>().Add(new ProcessedEvent { Key = key, ProcessedAt = DateTime.UtcNow });
    }
}

// ====================================================
// REGISTRATION — Quartz.NET
// ====================================================
services.AddQuartz(q =>
{
    var key = new JobKey(nameof(ProcessOutboxJob));
    q.AddJob<ProcessOutboxJob>(o => o.WithIdentity(key));
    q.AddTrigger(o => o
        .ForJob(key)
        .WithSimpleSchedule(s => s
            .WithIntervalInSeconds(10)
            .RepeatForever()));
});
services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);

// Register the interceptor with DbContext
services.AddDbContext<AppDbContext>((sp, opt) =>
{
    opt.UseSqlServer(connectionString);
    opt.AddInterceptors(sp.GetRequiredService<OutboxInterceptor>());
});
services.AddSingleton<OutboxInterceptor>();