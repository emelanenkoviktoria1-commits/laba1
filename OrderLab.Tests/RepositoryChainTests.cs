using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 2 (ЛР5). Цепочки декораторов: порядок наложения задаётся при сборке и меняет результат,
// а сами декораторы друг о друге не знают и работают в любом порядке.
public class RepositoryChainTests
{
    private static readonly DateTime Start = new DateTime(2026, 5, 1, 12, 0, 0);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static Order NewOrder(int number)
    {
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        return new Order(number, customer, 1000.0);
    }

    private static ScriptedOrderRepository StorageWithOrder()
    {
        ScriptedOrderRepository storage = new ScriptedOrderRepository();
        storage.Add(NewOrder(1));
        return storage;
    }

    // ----- журнал и кеш: что видит журнал -----

    [Fact]
    public void журнал_снаружи_кеша_фиксирует_оба_чтения()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(
            new CachingOrderRepository(StorageWithOrder(), new ManualTimeSource(Start), Lifetime, 10), log);

        repository.FindByNumber(1);
        repository.FindByNumber(1);

        Assert.Equal(2, log.Messages.Count);
    }

    [Fact]
    public void журнал_внутри_кеша_фиксирует_только_чтение_мимо_кеша()
    {
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new CachingOrderRepository(
            new LoggingOrderRepository(StorageWithOrder(), log), new ManualTimeSource(Start), Lifetime, 10);

        repository.FindByNumber(1);
        repository.FindByNumber(1);

        Assert.Single(log.Messages);
    }

    [Fact]
    public void в_обоих_порядках_хранилище_читается_один_раз()
    {
        ScriptedOrderRepository storageA = StorageWithOrder();
        ScriptedOrderRepository storageB = StorageWithOrder();
        OrderRepository loggingOutside = new LoggingOrderRepository(
            new CachingOrderRepository(storageA, new ManualTimeSource(Start), Lifetime, 10), new InMemoryOperationLog());
        OrderRepository cachingOutside = new CachingOrderRepository(
            new LoggingOrderRepository(storageB, new InMemoryOperationLog()), new ManualTimeSource(Start), Lifetime, 10);

        loggingOutside.FindByNumber(1);
        loggingOutside.FindByNumber(1);
        cachingOutside.FindByNumber(1);
        cachingOutside.FindByNumber(1);

        Assert.Equal(storageA.FindCalls, storageB.FindCalls);
    }

    // ----- журнал и повтор: что видит журнал -----

    [Fact]
    public void журнал_снаружи_повтора_видит_одну_операцию_без_сбоев()
    {
        ScriptedOrderRepository storage = StorageWithOrder();
        storage.FailNextCalls(2);
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(new RetryingOrderRepository(storage, 3), log);

        repository.FindByNumber(1);

        Assert.Single(log.Messages);
    }

    [Fact]
    public void журнал_внутри_повтора_видит_каждую_попытку_и_каждый_сбой()
    {
        ScriptedOrderRepository storage = StorageWithOrder();
        storage.FailNextCalls(2);
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new RetryingOrderRepository(new LoggingOrderRepository(storage, log), 3);

        repository.FindByNumber(1);

        // попытка 1: запись и ошибка, попытка 2: запись и ошибка, попытка 3: запись
        Assert.Equal(5, log.Messages.Count);
    }

    // ----- цепочка из трёх -----

    [Fact]
    public void цепочка_из_трёх_декораторов_возвращает_заказ_после_сбоя()
    {
        ScriptedOrderRepository storage = StorageWithOrder();
        storage.FailNextCalls(1);
        OrderRepository repository = new LoggingOrderRepository(
            new CachingOrderRepository(new RetryingOrderRepository(storage, 3), new ManualTimeSource(Start), Lifetime, 10),
            new InMemoryOperationLog());

        Assert.NotNull(repository.FindByNumber(1));
    }

    [Fact]
    public void в_цепочке_из_трёх_два_чтения_дают_две_попытки_хранилища()
    {
        ScriptedOrderRepository storage = StorageWithOrder();
        storage.FailNextCalls(1);
        OrderRepository repository = new LoggingOrderRepository(
            new CachingOrderRepository(new RetryingOrderRepository(storage, 3), new ManualTimeSource(Start), Lifetime, 10),
            new InMemoryOperationLog());

        repository.FindByNumber(1);   // первая попытка сбой, вторая успех
        repository.FindByNumber(1);   // из кеша

        Assert.Equal(2, storage.FindCalls);
    }

    [Fact]
    public void в_цепочке_из_трёх_журнал_снаружи_фиксирует_обе_операции()
    {
        ScriptedOrderRepository storage = StorageWithOrder();
        InMemoryOperationLog log = new InMemoryOperationLog();
        OrderRepository repository = new LoggingOrderRepository(
            new CachingOrderRepository(new RetryingOrderRepository(storage, 3), new ManualTimeSource(Start), Lifetime, 10), log);

        repository.FindByNumber(1);
        repository.FindByNumber(1);

        Assert.Equal(2, log.Messages.Count);
    }
}
