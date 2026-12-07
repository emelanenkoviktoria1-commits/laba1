namespace OrderLab.Tests.Doubles;

// Заглушка ЧУЖОГО API: возвращает заданные ответы и запоминает, что именно ей передали.
// Так тест проверяет преобразования адаптера, не обращаясь к настоящей службе.
public sealed class StubExternalDeliveryApi : ExternalDeliveryApi
{
    public int ResponseCode { get; set; } = ExternalDeliveryCodes.Ok;
    public string Tracking { get; set; } = "TRK-1";
    public int StatusCode { get; set; } = ExternalDeliveryCodes.StatusAccepted;
    public double Price { get; set; } = 500.0;

    public string LastAddressLine { get; private set; } = "";
    public double LastWeightPounds { get; private set; }
    public string LastTrackingNumber { get; private set; } = "";

    public int CreateShipment(string addressLine, double weightPounds, out string trackingNumber)
    {
        LastAddressLine = addressLine;
        LastWeightPounds = weightPounds;
        trackingNumber = Tracking;
        return ResponseCode;
    }

    public int GetShipmentStatus(string trackingNumber, out int statusCode)
    {
        LastTrackingNumber = trackingNumber;
        statusCode = StatusCode;
        return ResponseCode;
    }

    public int QuotePrice(string addressLine, double weightPounds, out double price)
    {
        LastAddressLine = addressLine;
        LastWeightPounds = weightPounds;
        price = Price;
        return ResponseCode;
    }
}
