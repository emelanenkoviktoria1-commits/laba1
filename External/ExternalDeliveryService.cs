namespace OrderLab;

// Имитация чужой службы доставки для демонстрации и проверки (настоящего сервера у нас нет).
// Это «чужой источник» из задания 1: счётчики обращений QuoteCalls и ShipCalls нужны для измерений в задании 5.
public sealed class ExternalDeliveryService : ExternalDeliveryApi
{
    // допустимый вес посылки, фунты
    public const double MaxWeightPounds = 150.0;

    private int nextNumber = 1;
    private readonly Dictionary<string, int> statuses = new Dictionary<string, int>();
    private int quoteCalls;
    private int shipCalls;

    public int QuoteCalls
    {
        get { return quoteCalls; }
    }

    public int ShipCalls
    {
        get { return shipCalls; }
    }

    public int CreateShipment(string addressLine, double weightPounds, out string trackingNumber)
    {
        shipCalls++;
        trackingNumber = "";

        int check = Check(addressLine, weightPounds);
        if (check != ExternalDeliveryCodes.Ok)
            return check;

        trackingNumber = "EX-" + nextNumber.ToString("D4");
        nextNumber++;
        statuses[trackingNumber] = ExternalDeliveryCodes.StatusAccepted;
        return ExternalDeliveryCodes.Ok;
    }

    public int GetShipmentStatus(string trackingNumber, out int statusCode)
    {
        statusCode = 0;
        if (!statuses.TryGetValue(trackingNumber, out statusCode))
            return ExternalDeliveryCodes.UnknownShipment;

        return ExternalDeliveryCodes.Ok;
    }

    public int QuotePrice(string addressLine, double weightPounds, out double price)
    {
        quoteCalls++;
        price = 0;

        int check = Check(addressLine, weightPounds);
        if (check != ExternalDeliveryCodes.Ok)
            return check;

        // тариф поставщика: 100 руб. за отправление плюс 15 руб. за фунт
        price = 100.0 + 15.0 * weightPounds;
        return ExternalDeliveryCodes.Ok;
    }

    private static int Check(string addressLine, double weightPounds)
    {
        if (string.IsNullOrWhiteSpace(addressLine))
            return ExternalDeliveryCodes.InvalidAddress;
        if (weightPounds > MaxWeightPounds)
            return ExternalDeliveryCodes.TooHeavy;

        return ExternalDeliveryCodes.Ok;
    }
}
