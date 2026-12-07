

namespace OrderLab;





// ЗАМЕСТИТЕЛЬ с кешем: подменяет службу доставки (тот же интерфейс DeliveryProvider) и решает, СТОИТ ЛИ
// вообще обращаться к настоящей службе: повторный расчёт стоимости для той же пары «адрес - вес» берётся из кеша.
// Чем это отличается от декоратора из задания 2: декоратор добавляет поведение вокруг работы (журнал, повтор)
// и всегда её выполняет; заместитель управляет доступом к объекту и может работу вообще не выполнять
// (кеш: не обращаться к службе, ленивая загрузка: не загружать до первого обращения).
// Кеш ограничен сроком годности и размером. Правила сброса: срок годности и явный вызов Invalidate
// (например, после смены тарифов). Кешируется только расчёт стоимости: отправление создаётся и статус
// запрашивается всегда у настоящей службы. Ошибки службы не кешируются.
public sealed class CachingDeliveryProvider : DeliveryProvider
{
    private readonly DeliveryProvider inner;
    private readonly ExpiringCache<(string, double), double> quotes;

    public CachingDeliveryProvider(DeliveryProvider inner, TimeSource time, TimeSpan lifetime, int maxEntries)
    {
        if (inner is null)
            throw new ArgumentNullException(nameof(inner));

        this.inner = inner;
        this.quotes = new ExpiringCache<(string, double), double>(time, lifetime, maxEntries);
    }

    public string Ship(ShippingAddress address, double weightKg)
    {
        return inner.Ship(address, weightKg);
    }

    public ShipmentStatus GetStatus(string trackingId)
    {
        return inner.GetStatus(trackingId);
    }

    public double Quote(ShippingAddress address, double weightKg)
    {
        if (address is null)
            throw new ArgumentNullException(nameof(address));

        (string, double) key = (address.ToString(), weightKg);

        double cached;
        if (quotes.TryGet(key, out cached))
            return cached;

        double price = inner.Quote(address, weightKg);
        quotes.Put(key, price);
        return price;
    }

    // Сброс кеша: следующие расчёты пойдут в настоящую службу.
    public void Invalidate()
    {
        quotes.Clear();
    }
}
