namespace OrderLab.Tests.Doubles;

// Репозиторий для тестов декораторов: хранит заказы в списке, считает обращения к каждой операции
// и умеет «сбоить» по сценарию: заданное число раз подряд или постоянно.
// Каждая попытка вызова считается, даже если закончилась сбоем.
public sealed class ScriptedOrderRepository : OrderRepository
{
    private readonly List<Order> orders = new List<Order>();
    private int saveCalls;
    private int findCalls;
    private int getAllCalls;
    private int failuresLeft;
    private Exception? permanentFailure;

    public int SaveCalls
    {
        get { return saveCalls; }
    }

    public int FindCalls
    {
        get { return findCalls; }
    }

    public int GetAllCalls
    {
        get { return getAllCalls; }
    }

    // Следующие count обращений завершатся сбоем связи (RepositoryUnavailableException).
    public void FailNextCalls(int count)
    {
        failuresLeft = count;
    }

    // Все обращения завершатся этим исключением.
    public void FailWith(Exception error)
    {
        permanentFailure = error;
    }

    // Положить заказ в хранилище, не считая это обращением.
    public void Add(Order order)
    {
        orders.Add(order);
    }

    public void Save(Order order)
    {
        saveCalls++;
        CheckFailure();
        orders.Add(order);
    }

    public Order? FindByNumber(int number)
    {
        findCalls++;
        CheckFailure();

        foreach (Order order in orders)
        {
            if (order.Number == number)
                return order;
        }
        return null;
    }

    public Order[] GetAll()
    {
        getAllCalls++;
        CheckFailure();
        return orders.ToArray();
    }

    private void CheckFailure()
    {
        if (permanentFailure is not null)
            throw permanentFailure;

        if (failuresLeft > 0)
        {
            failuresLeft--;
            throw new RepositoryUnavailableException("Сбой связи с хранилищем");
        }
    }
}
