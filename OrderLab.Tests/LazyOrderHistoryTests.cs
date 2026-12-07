using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 5 (ЛР5). Заместитель с ленивой загрузкой: история заказов клиента загружается
// только при первом обращении и только один раз.
public class LazyOrderHistoryTests
{
    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    private static Order NewOrder(int number, Customer customer)
    {
        return new Order(number, customer, 1000.0);
    }

    // ----- ленивость: до первого обращения ресурс не загружается -----

    [Fact]
    public void при_создании_история_не_загружается()
    {
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[0]);

        new LazyOrderHistory(NewCustomer(), loader);

        Assert.Equal(0, loader.LoadCalls);
    }

    [Fact]
    public void первое_обращение_загружает_историю_один_раз()
    {
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[0]);
        OrderHistory history = new LazyOrderHistory(NewCustomer(), loader);

        history.GetOrders();

        Assert.Equal(1, loader.LoadCalls);
    }

    [Fact]
    public void повторные_обращения_не_загружают_историю_заново()
    {
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[0]);
        OrderHistory history = new LazyOrderHistory(NewCustomer(), loader);

        history.GetOrders();
        history.GetOrders();
        history.GetOrders();

        Assert.Equal(1, loader.LoadCalls);
    }

    // ----- содержимое -----

    [Fact]
    public void история_содержит_загруженные_заказы()
    {
        Customer customer = NewCustomer();
        CountingHistoryLoader loader = new CountingHistoryLoader(
            new Order[] { NewOrder(1, customer), NewOrder(2, customer) });
        OrderHistory history = new LazyOrderHistory(customer, loader);

        Assert.Equal(2, history.GetOrders().Count);
    }

    [Fact]
    public void пустая_история_допустима()
    {
        OrderHistory history = new LazyOrderHistory(NewCustomer(), new CountingHistoryLoader(new Order[0]));

        Assert.Empty(history.GetOrders());
    }

    [Fact]
    public void заказы_возвращаются_в_порядке_загрузки()
    {
        Customer customer = NewCustomer();
        Order first = NewOrder(1, customer);
        Order second = NewOrder(2, customer);
        OrderHistory history = new LazyOrderHistory(customer, new CountingHistoryLoader(new Order[] { first, second }));

        Assert.Same(second, history.GetOrders()[1]);
    }

    [Fact]
    public void каждое_обращение_возвращает_новую_копию_списка()
    {
        Customer customer = NewCustomer();
        OrderHistory history = new LazyOrderHistory(customer, new CountingHistoryLoader(new Order[] { NewOrder(1, customer) }));

        IReadOnlyList<Order> first = history.GetOrders();
        IReadOnlyList<Order> second = history.GetOrders();

        Assert.NotSame(first, second);
    }

    [Fact]
    public void изменение_полученного_списка_не_искажает_историю()
    {
        Customer customer = NewCustomer();
        OrderHistory history = new LazyOrderHistory(customer, new CountingHistoryLoader(new Order[] { NewOrder(1, customer) }));
        Order[] received = (Order[])history.GetOrders();

        received[0] = NewOrder(99, customer);

        Assert.Equal(1, history.GetOrders()[0].Number);
    }

    // ----- у каждого клиента своя история -----

    [Fact]
    public void истории_разных_клиентов_загружаются_независимо()
    {
        CountingHistoryLoader firstLoader = new CountingHistoryLoader(new Order[0]);
        CountingHistoryLoader secondLoader = new CountingHistoryLoader(new Order[0]);
        OrderHistory first = new LazyOrderHistory(NewCustomer(), firstLoader);
        OrderHistory second = new LazyOrderHistory(NewCustomer(), secondLoader);

        first.GetOrders();

        Assert.Equal(0, secondLoader.LoadCalls);
    }

    // ----- ошибка загрузки не запоминается -----

    [Fact]
    public void ошибка_загрузки_пробрасывается()
    {
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[0]);
        loader.FailWith(new RepositoryUnavailableException("нет связи"));
        OrderHistory history = new LazyOrderHistory(NewCustomer(), loader);

        Assert.Throws<RepositoryUnavailableException>(() => history.GetOrders());
    }

    [Fact]
    public void после_ошибки_загрузки_следующее_обращение_пробует_снова()
    {
        Customer customer = NewCustomer();
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[] { NewOrder(1, customer) });
        loader.FailWith(new RepositoryUnavailableException("нет связи"));
        OrderHistory history = new LazyOrderHistory(customer, loader);
        Record.Exception(() => history.GetOrders());
        loader.StopFailing();

        Assert.Single(history.GetOrders());
    }

    [Fact]
    public void после_успешной_повторной_загрузки_обращения_к_источнику_прекращаются()
    {
        CountingHistoryLoader loader = new CountingHistoryLoader(new Order[0]);
        loader.FailWith(new RepositoryUnavailableException("нет связи"));
        OrderHistory history = new LazyOrderHistory(NewCustomer(), loader);
        Record.Exception(() => history.GetOrders());
        loader.StopFailing();
        history.GetOrders();

        history.GetOrders();

        Assert.Equal(2, loader.LoadCalls);   // сбой и одна успешная загрузка
    }

    // ----- защита аргументов -----

    [Fact]
    public void история_без_клиента_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new LazyOrderHistory(null!, new CountingHistoryLoader(new Order[0])));
    }

    [Fact]
    public void история_без_источника_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new LazyOrderHistory(NewCustomer(), null!));
    }

    // ----- настоящий источник: заказы клиента из репозитория -----

    [Fact]
    public void источник_отбирает_заказы_только_нужного_клиента()
    {
        Customer ivanov = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        Customer petrova = new Customer("Петрова Анна", "+7-900-444-55-66", "г. Казань, ул. Баумана, 5");
        InMemoryOrderRepository repository = new InMemoryOrderRepository();
        repository.Save(NewOrder(1, ivanov));
        repository.Save(NewOrder(2, petrova));
        repository.Save(NewOrder(3, ivanov));
        OrderHistoryLoader loader = new RepositoryOrderHistoryLoader(repository);

        Assert.Equal(2, loader.Load(ivanov).Length);
    }

    [Fact]
    public void источник_для_клиента_без_заказов_возвращает_пустой_список()
    {
        InMemoryOrderRepository repository = new InMemoryOrderRepository();
        OrderHistoryLoader loader = new RepositoryOrderHistoryLoader(repository);

        Assert.Empty(loader.Load(NewCustomer()));
    }

    [Fact]
    public void источник_без_репозитория_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new RepositoryOrderHistoryLoader(null!));
    }

    [Fact]
    public void источник_без_клиента_отклоняет_загрузку()
    {
        OrderHistoryLoader loader = new RepositoryOrderHistoryLoader(new InMemoryOrderRepository());

        Assert.Throws<ArgumentNullException>(() => loader.Load(null!));
    }

    [Fact]
    public void ленивая_история_вместе_с_репозиторием_загружает_заказы_клиента()
    {
        Customer ivanov = NewCustomer();
        InMemoryOrderRepository repository = new InMemoryOrderRepository();
        repository.Save(NewOrder(1, ivanov));
        OrderHistory history = new LazyOrderHistory(ivanov, new RepositoryOrderHistoryLoader(repository));

        Assert.Single(history.GetOrders());
    }
}
