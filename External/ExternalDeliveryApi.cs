namespace OrderLab;

// ЧУЖОЙ КОД: API внешней службы доставки. Изменить его нельзя, подстраиваться придётся адаптеру.
// Особенности чужого API:
//   - адрес принимается ОДНОЙ СТРОКОЙ в формате «дом улица, город»;
//   - вес принимается в ФУНТАХ;
//   - статусы возвращаются ЧИСЛОВЫМИ КОДАМИ;
//   - вместо исключений каждый метод возвращает ЧИСЛОВОЙ КОД ОТВЕТА (0 - успех), результат отдаётся через out.
public interface ExternalDeliveryApi
{
    int CreateShipment(string addressLine, double weightPounds, out string trackingNumber);

    int GetShipmentStatus(string trackingNumber, out int statusCode);

    int QuotePrice(string addressLine, double weightPounds, out double price);
}

// Числовые коды чужого API.
public static class ExternalDeliveryCodes
{
    public const int Ok = 0;
    public const int InvalidAddress = 1;
    public const int TooHeavy = 2;
    public const int ServiceUnavailable = 3;
    public const int UnknownShipment = 4;

    // коды статуса отправления
    public const int StatusAccepted = 10;
    public const int StatusInTransit = 20;
    public const int StatusDelivered = 30;
    public const int StatusFailed = 40;
}
