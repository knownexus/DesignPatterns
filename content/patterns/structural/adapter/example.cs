// Target interface — what our system expects
public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(string customerId, decimal amount, string currency, CancellationToken ct);
    Task<RefundResult>  RefundAsync(string transactionId, decimal amount, CancellationToken ct);
}

// Adaptee — legacy SDK, cannot change
public sealed class LegacyStripeClient
{
    public string ProcessPayment(string customer, int amountPence, string currency)
        => "stripe_" + Guid.NewGuid().ToString("N");

    public bool ReverseCharge(string transactionRef, int amountPence) => true;
}

// Adapter — bridges the gap
public sealed class StripeAdapter : IPaymentGateway
{
    private readonly LegacyStripeClient _stripe;
    public StripeAdapter(LegacyStripeClient stripe) => _stripe = stripe;

    public Task<PaymentResult> ChargeAsync(
        string customerId, decimal amount, string currency, CancellationToken ct)
    {
        var pence = (int)(amount * 100);
        var txn   = _stripe.ProcessPayment(customerId, pence, currency);
        return Task.FromResult(new PaymentResult(txn, amount, currency, DateTime.UtcNow));
    }

    public Task<RefundResult> RefundAsync(
        string transactionId, decimal amount, CancellationToken ct)
    {
        var success = _stripe.ReverseCharge(transactionId, (int)(amount * 100));
        return Task.FromResult(success
            ? RefundResult.Success(transactionId, amount)
            : RefundResult.Failure("Rejected by gateway"));
    }
}

// DI registration
services.AddSingleton<LegacyStripeClient>();
services.AddScoped<IPaymentGateway, StripeAdapter>();