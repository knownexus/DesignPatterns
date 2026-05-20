// ====================================================
// CHAIN OF RESPONSIBILITY — Approval workflow
// ====================================================
public abstract class ApprovalHandler
{
    protected ApprovalHandler? _next;

    // Fluent chaining — returns next for easy setup
    public ApprovalHandler SetNext(ApprovalHandler next) { _next = next; return next; }

    public abstract Task<ApprovalResult> HandleAsync(ExpenseRequest req, CancellationToken ct);
}

public sealed class TeamLeadApproval : ApprovalHandler
{
    public override async Task<ApprovalResult> HandleAsync(ExpenseRequest req, CancellationToken ct)
    {
        if (req.Amount <= 500m)
            return ApprovalResult.Approved("Team Lead", DateTime.UtcNow);

        return _next is not null
            ? await _next.HandleAsync(req, ct)
            : ApprovalResult.Rejected("No approver available");
    }
}

public sealed class ManagerApproval : ApprovalHandler
{
    public override async Task<ApprovalResult> HandleAsync(ExpenseRequest req, CancellationToken ct)
    {
        if (req.Amount <= 5_000m)
            return ApprovalResult.Approved("Manager", DateTime.UtcNow);

        return _next is not null
            ? await _next.HandleAsync(req, ct)
            : ApprovalResult.Rejected("Requires director sign-off");
    }
}

public sealed class DirectorApproval : ApprovalHandler
{
    public override async Task<ApprovalResult> HandleAsync(ExpenseRequest req, CancellationToken ct)
    {
        if (req.Amount <= 50_000m)
            return ApprovalResult.Approved("Director", DateTime.UtcNow);

        return ApprovalResult.Rejected("Exceeds director limit — board approval required");
    }
}

// Wire up chain
var chain = new TeamLeadApproval();
chain.SetNext(new ManagerApproval())
     .SetNext(new DirectorApproval());

var result = await chain.HandleAsync(new ExpenseRequest(1_200m, "Conference"), ct);

// ====================================================
// ASP.NET CORE MIDDLEWARE — built-in CoR
// ====================================================
app.UseExceptionHandler("/error");   // 1. Handle exceptions
app.UseHttpsRedirection();           // 2. Redirect to HTTPS
app.UseAuthentication();             // 3. Who are you?
app.UseAuthorization();              // 4. Can you do this?
app.UseRateLimiter();                // 5. Too many requests?
app.MapControllers();                // 6. Route to endpoint (terminal)

// Custom middleware — it's just CoR
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Request-Id"] = Guid.NewGuid().ToString();
    await next(context);  // pass to next handler in chain
});