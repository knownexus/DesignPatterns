// ====================================================
// SPECIFICATION BASE
// ====================================================
public abstract class Specification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T entity) =>
        ToExpression().Compile()(entity);

    public Specification<T> And(Specification<T> other)  => new And<T>(this, other);
    public Specification<T> Or(Specification<T> other)   => new Or<T>(this, other);
    public Specification<T> Not()                        => new Not<T>(this);
}

// Combinators
internal sealed class And<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var l = left.ToExpression();
        var r = right.ToExpression();
        var p = Expression.Parameter(typeof(T));
        return Expression.Lambda<Func<T, bool>>(
            Expression.AndAlso(Expression.Invoke(l, p), Expression.Invoke(r, p)), p);
    }
}

internal sealed class Or<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var l = left.ToExpression();
        var r = right.ToExpression();
        var p = Expression.Parameter(typeof(T));
        return Expression.Lambda<Func<T, bool>>(
            Expression.OrElse(Expression.Invoke(l, p), Expression.Invoke(r, p)), p);
    }
}

internal sealed class Not<T>(Specification<T> inner) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var i = inner.ToExpression();
        var p = Expression.Parameter(typeof(T));
        return Expression.Lambda<Func<T, bool>>(
            Expression.Not(Expression.Invoke(i, p)), p);
    }
}

// ====================================================
// DOMAIN SPECIFICATIONS — named business rules
// ====================================================
public sealed class ActiveCustomerSpec : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() =>
        c => c.Status == CustomerStatus.Active;
}

public sealed class PremiumCustomerSpec : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() =>
        c => c.Tier == CustomerTier.Premium || c.Tier == CustomerTier.Vip;
}

public sealed class CustomerWithCreditSpec : Specification<Customer>
{
    private readonly decimal _minimum;
    public CustomerWithCreditSpec(decimal minimum) => _minimum = minimum;
    public override Expression<Func<Customer, bool>> ToExpression() =>
        c => c.CreditLimit >= _minimum;
}

// ====================================================
// COMPOSING AND QUERYING
// ====================================================
// Build complex rule from named simple rules
var loanEligible = new ActiveCustomerSpec()
    .And(new PremiumCustomerSpec())
    .And(new CustomerWithCreditSpec(10_000m));

// In-memory check
bool eligible = loanEligible.IsSatisfiedBy(customer);

// EF Core query — translated to SQL WHERE clause!
var eligibleCustomers = await _ctx.Customers
    .Where(loanEligible.ToExpression())
    .ToListAsync(ct);