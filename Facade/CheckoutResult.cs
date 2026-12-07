namespace OrderLab;

// Результат оформления заказа.
public sealed class CheckoutResult
{
    private readonly double total;
    private readonly string trackingId;
    private readonly bool notificationSent;

    public CheckoutResult(double total, string trackingId, bool notificationSent)
    {
        this.total = total;
        this.trackingId = trackingId;
        this.notificationSent = notificationSent;
    }

    public double Total
    {
        get { return total; }
    }

    public string TrackingId
    {
        get { return trackingId; }
    }

    public bool NotificationSent
    {
        get { return notificationSent; }
    }
}
