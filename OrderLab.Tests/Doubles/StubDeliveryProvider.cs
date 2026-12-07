namespace OrderLab.Tests.Doubles;

// Поставщик доставки для тестов заместителя: считает обращения и может «сбоить» по команде.
public sealed class StubDeliveryProvider : DeliveryProvider
{
    private int quoteCalls;
    private int shipCalls;
    private int statusCalls;

    public double QuotePrice { get; set; } = 500.0;
    public string Tracking { get; set; } = "TRK-1";
    public Exception? QuoteFailure { get; set; }
    public Exception? ShipFailure { get; set; }

    public int QuoteCalls
    {
        get { return quoteCalls; }
    }

    public int ShipCalls
    {
        get { return shipCalls; }
    }

    public int StatusCalls
    {
        get { return statusCalls; }
    }

    public string Ship(ShippingAddress address, double weightKg)
    {
        shipCalls++;
        if (ShipFailure is not null)
            throw ShipFailure;
        return Tracking;
    }

    public ShipmentStatus GetStatus(string trackingId)
    {
        statusCalls++;
        return ShipmentStatus.Accepted;
    }

    public double Quote(ShippingAddress address, double weightKg)
    {
        quoteCalls++;
        if (QuoteFailure is not null)
            throw QuoteFailure;
        return QuotePrice;
    }
}
