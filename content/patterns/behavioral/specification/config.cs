// With Ardalis.Specification:
public sealed class ActivePremiumCustomers : Specification<Customer>
{
    public ActivePremiumCustomers()
    {
        Query.Where(c => c.Status == CustomerStatus.Active)
             .Where(c => c.Tier == CustomerTier.Premium);
    }
}