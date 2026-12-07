namespace OrderLab;

// ИНТЕРФЕЙС ПРОЕКТА для службы доставки. Клиентский код работает только с ним:
// адрес структурированный, вес в килограммах, статус перечислением, отказ выражается исключением.
public interface DeliveryProvider
{
    // Создаёт отправление и возвращает номер для отслеживания. При отказе бросает DeliveryException.
    string Ship(ShippingAddress address, double weightKg);

    ShipmentStatus GetStatus(string trackingId);

    // Стоимость доставки в рублях.
    double Quote(ShippingAddress address, double weightKg);
}
