namespace OrderLab;

// ДЕКОРАТОР «журнал операций»: записывает в журнал каждое обращение к репозиторию и ошибки,
// а саму работу передаёт вложенному репозиторию. Знает только интерфейс OrderRepository.
public sealed class LoggingOrderRepository : OrderRepository
{
    private readonly OrderRepository inner;
    private readonly OperationLog log;

    public LoggingOrderRepository(OrderRepository inner, OperationLog log)
    {
        if (inner is null)
            throw new ArgumentNullException(nameof(inner));
        if (log is null)
            throw new ArgumentNullException(nameof(log));

        this.inner = inner;
        this.log = log;
    }

    public void Save(Order order)
    {
        if (order is null)
            throw new ArgumentNullException(nameof(order));

        string operation = $"Save: заказ №{order.Number}";
        log.Write(operation);
        try
        {
            inner.Save(order);
        }
        catch (Exception error)
        {
            log.Write($"{operation}: ошибка {error.GetType().Name}");
            throw;
        }
    }

    public Order? FindByNumber(int number)
    {
        string operation = $"FindByNumber: {number}";
        log.Write(operation);
        try
        {
            return inner.FindByNumber(number);
        }
        catch (Exception error)
        {
            log.Write($"{operation}: ошибка {error.GetType().Name}");
            throw;
        }
    }

    public Order[] GetAll()
    {
        log.Write("GetAll");
        try
        {
            return inner.GetAll();
        }
        catch (Exception error)
        {
            log.Write($"GetAll: ошибка {error.GetType().Name}");
            throw;
        }
    }
}
