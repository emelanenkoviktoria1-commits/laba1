namespace OrderLab;

// ЗАМЕСТИТЕЛЬ с ленивой загрузкой: история заказов клиента НЕ загружается при создании объекта,
// а только при первом обращении к GetOrders, и загружается один раз.
// Если загрузка завершилась ошибкой, результат не запоминается: следующее обращение попробует снова.
// Наружу отдаётся копия списка, поэтому внутреннее состояние не искажается.
public sealed class LazyOrderHistory : OrderHistory
{
    private readonly Customer customer;
    private readonly OrderHistoryLoader loader;
    private Order[]? loaded;

    public LazyOrderHistory(Customer customer, OrderHistoryLoader loader)
    {
        if (customer is null)
            throw new ArgumentNullException(nameof(customer));
        if (loader is null)
            throw new ArgumentNullException(nameof(loader));

        this.customer = customer;
        this.loader = loader;
    }

    public IReadOnlyList<Order> GetOrders()
    {
        if (loaded is null)
            loaded = loader.Load(customer);

        return (Order[])loaded.Clone();
    }
}
