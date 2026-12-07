namespace OrderLab;

// ДЕКОРАТОР «кеш чтения»: повторное чтение заказа по номеру берётся из кеша без обращения к вложенному репозиторию.
// Кеш ограничен СРОКОМ ГОДНОСТИ и РАЗМЕРОМ (ExpiringCache). Правила сброса: срок годности и запись заказа
// (после Save запись об этом заказе удаляется, и следующее чтение идёт во вложенный репозиторий).
// Не найденный заказ (null) не кешируется. GetAll не кешируется.
public sealed class CachingOrderRepository : OrderRepository
{
    private readonly OrderRepository inner;
    private readonly ExpiringCache<int, Order> cache;

    public CachingOrderRepository(OrderRepository inner, TimeSource time, TimeSpan lifetime, int maxEntries)
    {
        if (inner is null)
            throw new ArgumentNullException(nameof(inner));

        this.inner = inner;
        this.cache = new ExpiringCache<int, Order>(time, lifetime, maxEntries);
    }

    public void Save(Order order)
    {
        if (order is null)
            throw new ArgumentNullException(nameof(order));

        inner.Save(order);
        cache.Remove(order.Number);
    }

    public Order? FindByNumber(int number)
    {
        Order? cached;
        if (cache.TryGet(number, out cached))
            return cached;

        Order? found = inner.FindByNumber(number);
        if (found is not null)
            cache.Put(number, found);

        return found;
    }

    public Order[] GetAll()
    {
        return inner.GetAll();
    }
}
