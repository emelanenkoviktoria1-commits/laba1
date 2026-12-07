namespace OrderLab;

// История заказов клиента.
public interface OrderHistory
{
    IReadOnlyList<Order> GetOrders();
}

// Источник, из которого история загружается (дорогая операция: база данных, служба).
public interface OrderHistoryLoader
{
    Order[] Load(Customer customer);
}

// Настоящий источник: заказы клиента берутся из репозитория заказов.
public sealed class RepositoryOrderHistoryLoader : OrderHistoryLoader
{
    private readonly OrderRepository repository;

    public RepositoryOrderHistoryLoader(OrderRepository repository)
    {
        if (repository is null)
            throw new ArgumentNullException(nameof(repository));

        this.repository = repository;
    }

    // Клиентов различаем по телефону.
    public Order[] Load(Customer customer)
    {
        if (customer is null)
            throw new ArgumentNullException(nameof(customer));

        List<Order> result = new List<Order>();
        foreach (Order order in repository.GetAll())
        {
            if (order.Customer.Phone == customer.Phone)
                result.Add(order);
        }
        return result.ToArray();
    }
}
