// ====================================================
// FACADE — Order placement orchestration
// ====================================================
public sealed class OrderFacade
{
    private readonly IInventoryService    _inventory;
    private readonly IPaymentGateway      _payment;
    private readonly IShippingService     _shipping;
    private readonly INotificationService _notifications;
    private readonly IOrderRepository     _orders;

    public OrderFacade(IInventoryService inventory, IPaymentGateway payment,
        IShippingService shipping, INotificationService notifications,
        IOrderRepository orders)
    {
        _inventory     = inventory;
        _payment       = payment;
        _shipping      = shipping;
        _notifications = notifications;
        _orders        = orders;
    }

    // Client calls this single method — no subsystem knowledge needed
    public async Task<PlaceOrderResult> PlaceOrderAsync(
        PlaceOrderRequest request, CancellationToken ct)
    {
        // 1. Reserve inventory
        var reservation = await _inventory.ReserveAsync(request.Items, ct);
        if (!reservation.Success)
            return PlaceOrderResult.Failed($"Out of stock: {reservation.Reason}");

        // 2. Process payment (compensate reservation if it fails)
        PaymentResult payment;
        try
        {
            payment = await _payment.ChargeAsync(
                request.CustomerId, reservation.Total, "GBP", ct);
        }
        catch
        {
            await _inventory.ReleaseAsync(reservation.Id, ct);
            return PlaceOrderResult.Failed("Payment declined");
        }

        // 3. Create order
        var order = Order.Create(OrderId.New(), request.CustomerId);
        foreach (var item in request.Items)
            order.AddLine(item.ProductId, item.Quantity, item.UnitPrice);
        order.Submit();
        _orders.Add(order);

        // 4. Arrange shipping
        var shipment = await _shipping.CreateShipmentAsync(order, request.Address, ct);

        // 5. Notify customer
        await _notifications.SendOrderConfirmationAsync(request.CustomerId, order.Id, ct);

        return PlaceOrderResult.Success(order.Id, payment.TransactionId, shipment.TrackingNumber);
    }
}