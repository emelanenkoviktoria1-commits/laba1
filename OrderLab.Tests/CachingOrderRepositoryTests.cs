using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 2 (ЛР5). Декоратор «кеш чтения»: срок годности, размер, правила сброса.
public class CachingOrderRepositoryTests
{
    private static readonly DateTime Start = new DateTime(2026, 5, 1, 12, 0, 0);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static Order NewOrder(int number)
    {
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        return new Order(number, customer, 1000.0);
    }

    private static OrderRepository NewCache(ScriptedOrderRepository inner, ManualTimeSource time, int maxEntries)
    {
        return new CachingOrderRepository(inner, time, Lifetime, maxEntries);
    }

    // ----- повторное чтение берётся из кеша -----

    [Fact]
    public void повторное_чтение_не_обращается_к_вложенному_репозиторию()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);

        repository.FindByNumber(1);
        repository.FindByNumber(1);

        Assert.Equal(1, inner.FindCalls);
    }

    [Fact]
    public void повторное_чтение_возвращает_тот_же_заказ()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        Order order = NewOrder(1);
        inner.Add(order);
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);
        repository.FindByNumber(1);

        Assert.Same(order, repository.FindByNumber(1));
    }

    [Fact]
    public void разные_номера_кешируются_отдельно()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.Add(NewOrder(2));
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);

        repository.FindByNumber(1);
        repository.FindByNumber(2);
        repository.FindByNumber(1);
        repository.FindByNumber(2);

        Assert.Equal(2, inner.FindCalls);
    }

    [Fact]
    public void отсутствующий_заказ_не_кешируется()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);

        repository.FindByNumber(1);
        repository.FindByNumber(1);

        Assert.Equal(2, inner.FindCalls);
    }

    [Fact]
    public void сбой_вложенного_репозитория_не_кешируется()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.FailNextCalls(1);
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);
        Record.Exception(() => repository.FindByNumber(1));

        Assert.NotNull(repository.FindByNumber(1));
    }

    // ----- срок годности: границы -----

    [Fact]
    public void чтение_за_тик_до_конца_срока_берётся_из_кеша()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        ManualTimeSource time = new ManualTimeSource(Start);
        OrderRepository repository = NewCache(inner, time, 10);
        repository.FindByNumber(1);
        time.Advance(Lifetime - TimeSpan.FromTicks(1));

        repository.FindByNumber(1);

        Assert.Equal(1, inner.FindCalls);
    }

    [Fact]
    public void чтение_ровно_по_истечении_срока_идёт_во_вложенный_репозиторий()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        ManualTimeSource time = new ManualTimeSource(Start);
        OrderRepository repository = NewCache(inner, time, 10);
        repository.FindByNumber(1);
        time.Advance(Lifetime);

        repository.FindByNumber(1);

        Assert.Equal(2, inner.FindCalls);
    }

    // ----- правило сброса: запись заказа -----

    [Fact]
    public void запись_заказа_сбрасывает_его_кеш()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        Order order = NewOrder(1);
        inner.Add(order);
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);
        repository.FindByNumber(1);

        repository.Save(order);
        repository.FindByNumber(1);

        Assert.Equal(2, inner.FindCalls);
    }

    [Fact]
    public void запись_одного_заказа_не_сбрасывает_кеш_другого()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);
        repository.FindByNumber(1);

        repository.Save(NewOrder(2));
        repository.FindByNumber(1);

        Assert.Equal(1, inner.FindCalls);
    }

    [Fact]
    public void запись_передаётся_вложенному_репозиторию()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);

        repository.Save(NewOrder(1));

        Assert.Equal(1, inner.SaveCalls);
    }

    [Fact]
    public void сбой_записи_пробрасывается_через_кеш()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        Order order = NewOrder(1);
        inner.Add(order);
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);
        repository.FindByNumber(1);
        inner.FailNextCalls(1);

        Assert.Throws<RepositoryUnavailableException>(() => repository.Save(order));
    }

    // ----- ограничение размера -----

    [Fact]
    public void при_переполнении_кеша_самый_старый_заказ_читается_заново()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.Add(NewOrder(2));
        inner.Add(NewOrder(3));
        ManualTimeSource time = new ManualTimeSource(Start);
        OrderRepository repository = NewCache(inner, time, 2);
        repository.FindByNumber(1);
        time.Advance(TimeSpan.FromSeconds(1));
        repository.FindByNumber(2);
        time.Advance(TimeSpan.FromSeconds(1));
        repository.FindByNumber(3);   // кеш на два заказа: вытеснен заказ 1

        repository.FindByNumber(1);

        Assert.Equal(4, inner.FindCalls);
    }

    [Fact]
    public void при_переполнении_кеша_новые_заказы_остаются_в_кеше()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.Add(NewOrder(2));
        inner.Add(NewOrder(3));
        ManualTimeSource time = new ManualTimeSource(Start);
        OrderRepository repository = NewCache(inner, time, 2);
        repository.FindByNumber(1);
        time.Advance(TimeSpan.FromSeconds(1));
        repository.FindByNumber(2);
        time.Advance(TimeSpan.FromSeconds(1));
        repository.FindByNumber(3);

        repository.FindByNumber(3);

        Assert.Equal(3, inner.FindCalls);
    }

    // ----- получение всех заказов не кешируется -----

    [Fact]
    public void получение_всех_заказов_всегда_идёт_во_вложенный_репозиторий()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        OrderRepository repository = NewCache(inner, new ManualTimeSource(Start), 10);

        repository.GetAll();
        repository.GetAll();

        Assert.Equal(2, inner.GetAllCalls);
    }

    // ----- защита конструктора -----

    [Fact]
    public void кеш_без_вложенного_репозитория_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CachingOrderRepository(null!, new ManualTimeSource(Start), Lifetime, 10));
    }

    [Fact]
    public void кеш_с_нулевым_сроком_годности_не_создаётся()
    {
        Assert.Throws<ArgumentException>(() =>
            new CachingOrderRepository(new ScriptedOrderRepository(), new ManualTimeSource(Start), TimeSpan.Zero, 10));
    }

    [Fact]
    public void кеш_нулевого_размера_не_создаётся()
    {
        Assert.Throws<ArgumentException>(() =>
            new CachingOrderRepository(new ScriptedOrderRepository(), new ManualTimeSource(Start), Lifetime, 0));
    }
}
