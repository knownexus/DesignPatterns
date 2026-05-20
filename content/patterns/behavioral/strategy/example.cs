// ====================================================
// STRATEGY — Shipping cost calculation
// ====================================================
public interface IShippingStrategy
{
    string      Name              { get; }
    Money       Calculate(Order order, Address destination);
    TimeSpan    EstimatedDelivery { get; }
}

public sealed class StandardShipping : IShippingStrategy
{
    public string   Name              => "Standard";
    public TimeSpan EstimatedDelivery => TimeSpan.FromDays(5);

    public Money Calculate(Order order, Address _) =>
        new(order.Weight < 1m ? 2.99m : 4.99m + (order.Weight - 1m) * 0.50m, "GBP");
}

public sealed class ExpressShipping : IShippingStrategy
{
    public string   Name              => "Express (Next Day)";
    public TimeSpan EstimatedDelivery => TimeSpan.FromDays(1);

    public Money Calculate(Order order, Address _) =>
        new(9.99m + order.Weight * 0.75m, "GBP");
}

public sealed class FreeShipping : IShippingStrategy
{
    public string   Name              => "Free";
    public TimeSpan EstimatedDelivery => TimeSpan.FromDays(7);
    public Money    Calculate(Order _, Address __) => new(0m, "GBP");
}

// Context — uses any strategy, can swap at runtime
public sealed class ShippingCalculator
{
    private IShippingStrategy _strategy;
    public ShippingCalculator(IShippingStrategy strategy) => _strategy = strategy;
    public void         SetStrategy(IShippingStrategy s)  => _strategy = s;
    public ShippingQuote GetQuote(Order o, Address a) =>
        new(_strategy.Name, _strategy.Calculate(o, a), _strategy.EstimatedDelivery);
}

// ====================================================
// FUNCTIONAL STRATEGY — delegates for simple cases
// ====================================================
public sealed class PricingEngine
{
    private readonly Dictionary<string, Func<decimal, decimal>> _strategies = new()
    {
        ["standard"] = p => p,
        ["10pct"]    = p => p * 0.90m,
        ["vip"]      = p => p * 0.80m,
        ["staff"]    = p => p * 0.50m
    };

    public decimal Apply(string tier, decimal price) =>
        _strategies.TryGetValue(tier, out var fn) ? fn(price) : price;

    // Easy to add new strategies without touching existing code
    public void Register(string tier, Func<decimal, decimal> fn) => _strategies[tier] = fn;
}