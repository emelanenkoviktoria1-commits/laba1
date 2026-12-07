namespace OrderLab;

// ДЕКОРАТОР «повтор при сбое»: если вложенный репозиторий сообщил о сбое связи (RepositoryUnavailableException),
// операция повторяется до maxAttempts попыток всего. Другие исключения пробрасываются сразу, без повторов.
// Внимание: повтор записи безопасен, только если сбой не наступил ПОСЛЕ фактической записи
// (иначе заказ может сохраниться дважды). Для настоящей базы операция записи должна быть идемпотентной.
public sealed class RetryingOrderRepository : OrderRepository
{
    private readonly OrderRepository inner;
    private readonly int maxAttempts;

    public RetryingOrderRepository(OrderRepository inner, int maxAttempts)
    {
        if (inner is null)
            throw new ArgumentNullException(nameof(inner));
        if (maxAttempts <= 0)
            throw new ArgumentException("Число попыток должно быть положительным");

        this.inner = inner;
        this.maxAttempts = maxAttempts;
    }

    public void Save(Order order)
    {
        Execute(() =>
        {
            inner.Save(order);
            return true;
        });
    }

    public Order? FindByNumber(int number)
    {
        return Execute(() => inner.FindByNumber(number));
    }

    public Order[] GetAll()
    {
        return Execute(() => inner.GetAll());
    }

    private T Execute<T>(Func<T> action)
    {
        int attempt = 1;
        while (true)
        {
            try
            {
                return action();
            }
            catch (RepositoryUnavailableException)
            {
                if (attempt >= maxAttempts)
                    throw;

                attempt++;
            }
        }
    }
}
