namespace OrderLab;


public sealed class ExternalDeliveryAdapter : DeliveryProvider
{
    private const double PoundsPerKilogram = 2.20462;

    private readonly ExternalDeliveryApi api;

    public ExternalDeliveryAdapter(ExternalDeliveryApi api)
    {
        if (api is null)
            throw new ArgumentNullException(nameof(api));

        this.api = api;
    }

    public string Ship(ShippingAddress address, double weightKg)
    {
        if (address is null)
            throw new ArgumentNullException(nameof(address));

        string trackingNumber;
        int code = api.CreateShipment(ToAddressLine(address), ToPounds(weightKg), out trackingNumber);
        ThrowIfError(code);
        return trackingNumber;
    }

    public ShipmentStatus GetStatus(string trackingId)
    {
        int statusCode;
        int code = api.GetShipmentStatus(trackingId, out statusCode);
        ThrowIfError(code);
        return ToStatus(statusCode);
    }

    public double Quote(ShippingAddress address, double weightKg)
    {
        if (address is null)
            throw new ArgumentNullException(nameof(address));

        double price;
        int code = api.QuotePrice(ToAddressLine(address), ToPounds(weightKg), out price);
        ThrowIfError(code);
        return price;
    }

    // преобразование формата: структурированный адрес -> одна строка «дом улица, город»
    private static string ToAddressLine(ShippingAddress address)
    {
        return address.House + " " + address.Street + ", " + address.City;
    }

    // преобразование единиц: килограммы -> фунты
    private static double ToPounds(double kilograms)
    {
        return kilograms * PoundsPerKilogram;
    }

    // преобразование числового кода статуса в перечисление
    private static ShipmentStatus ToStatus(int statusCode)
    {
        switch (statusCode)
        {
            case ExternalDeliveryCodes.StatusAccepted:
                return ShipmentStatus.Accepted;
            case ExternalDeliveryCodes.StatusInTransit:
                return ShipmentStatus.InTransit;
            case ExternalDeliveryCodes.StatusDelivered:
                return ShipmentStatus.Delivered;
            case ExternalDeliveryCodes.StatusFailed:
                return ShipmentStatus.Failed;
            default:
                throw new DeliveryException($"Служба доставки вернула неизвестный код статуса: {statusCode}");
        }
    }

    // преобразование кода ответа в исключение
    private static void ThrowIfError(int code)
    {
        switch (code)
        {
            case ExternalDeliveryCodes.Ok:
                return;
            case ExternalDeliveryCodes.InvalidAddress:
                throw new DeliveryException("Адрес не принят службой доставки");
            case ExternalDeliveryCodes.TooHeavy:
                throw new DeliveryException("Превышен допустимый вес посылки");
            case ExternalDeliveryCodes.ServiceUnavailable:
                throw new DeliveryUnavailableException("Служба доставки временно недоступна");
            case ExternalDeliveryCodes.UnknownShipment:
                throw new DeliveryException("Отправление не найдено");
            default:
                throw new DeliveryException($"Служба доставки вернула неизвестный код ответа: {code}");
        }
    }
}
