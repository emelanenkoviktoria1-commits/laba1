namespace OrderLab.Tests.Doubles;

// Источник истории заказов для тестов ленивой загрузки: считает загрузки и может отказать.
public sealed class CountingHistoryLoader : OrderHistoryLoader
{
    private readonly Order[] orders;
    private int loadCalls;
    private Exception? failure;

    public CountingHistoryLoader(Order[] orders)
    {
        this.orders = orders;
    }

    public int LoadCalls
    {
        get { return loadCalls; }
    }

    public void FailWith(Exception error)
    {
        failure = error;
    }

    public void StopFailing()
    {
        failure = null;
    }

    public Order[] Load(Customer customer)
    {
        loadCalls++;
        if (failure is not null)
            throw failure;
        return (Order[])orders.Clone();
    }
}
