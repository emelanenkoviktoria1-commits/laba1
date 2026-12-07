using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 2 (ЛР5). Декоратор «журнал операций».
public class LoggingOrderRepositoryTests
{
    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    private static Order NewOrder(int number)
    {
        return new Order(number, NewCustomer(), 1000.0);
    }

    // ----- запись в журнал -----

    [Fact]
    public void сохранение_записывается_в_журнал()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), log);

        repository.Save(NewOrder(5));

        Assert.Equal("Save: заказ №5", log.Messages[0]);
    }

    [Fact]
    public void поиск_записывается_в_журнал()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), log);

        repository.FindByNumber(5);

        Assert.Equal("FindByNumber: 5", log.Messages[0]);
    }

    [Fact]
    public void получение_всех_заказов_записывается_в_журнал()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), log);

        repository.GetAll();

        Assert.Equal("GetAll", log.Messages[0]);
    }

    [Fact]
    public void успешная_операция_даёт_ровно_одну_запись()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), log);

        repository.Save(NewOrder(5));

        Assert.Single(log.Messages);
    }

    // ----- работа передаётся вложенному репозиторию -----

    [Fact]
    public void сохранение_передаётся_вложенному_репозиторию()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        OrderRepository repository = new LoggingOrderRepository(inner, new InMemoryOperationLog());

        repository.Save(NewOrder(5));

        Assert.Equal(1, inner.SaveCalls);
    }

    [Fact]
    public void найденный_заказ_возвращается_без_изменений()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        Order order = NewOrder(5);
        inner.Add(order);
        OrderRepository repository = new LoggingOrderRepository(inner, new InMemoryOperationLog());

        Assert.Same(order, repository.FindByNumber(5));
    }

    [Fact]
    public void отсутствующий_заказ_возвращается_как_null()
    {
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), new InMemoryOperationLog());

        Assert.Null(repository.FindByNumber(5));
    }

    [Fact]
    public void все_заказы_возвращаются_без_изменений()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.Add(NewOrder(2));
        OrderRepository repository = new LoggingOrderRepository(inner, new InMemoryOperationLog());

        Assert.Equal(2, repository.GetAll().Length);
    }

    // ----- ошибки -----

    [Fact]
    public void сбой_вложенного_репозитория_пробрасывается()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        OrderRepository repository = new LoggingOrderRepository(inner, new InMemoryOperationLog());

        Assert.Throws<RepositoryUnavailableException>(() => repository.FindByNumber(5));
    }

    [Fact]
    public void сбой_записывается_в_журнал_отдельной_записью()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(inner, log);

        Record.Exception(() => repository.FindByNumber(5));

        Assert.Equal("FindByNumber: 5: ошибка RepositoryUnavailableException", log.Messages[1]);
    }

    [Fact]
    public void сбой_сохранения_записывается_в_журнал()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(inner, log);

        Record.Exception(() => repository.Save(NewOrder(5)));

        Assert.Equal("Save: заказ №5: ошибка RepositoryUnavailableException", log.Messages[1]);
    }

    [Fact]
    public void сохранение_пустого_заказа_отклоняется()
    {
        OrderRepository repository = new LoggingOrderRepository(new ScriptedOrderRepository(), new InMemoryOperationLog());

        Assert.Throws<ArgumentNullException>(() => repository.Save(null!));
    }

    // ----- защита конструктора -----

    [Fact]
    public void журнал_без_вложенного_репозитория_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new LoggingOrderRepository(null!, new InMemoryOperationLog()));
    }

    [Fact]
    public void журнал_без_журнала_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new LoggingOrderRepository(new ScriptedOrderRepository(), null!));
    }
}
