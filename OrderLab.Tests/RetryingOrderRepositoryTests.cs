using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 2 (ЛР5). Декоратор «повтор при сбое»: повторяются только сбои связи, число попыток ограничено.
public class RetryingOrderRepositoryTests
{
    private static Order NewOrder(int number)
    {
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        return new Order(number, customer, 1000.0);
    }

    // ----- успех и повторы -----

    [Fact]
    public void без_сбоя_операция_выполняется_один_раз()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        repository.FindByNumber(1);

        Assert.Equal(1, inner.FindCalls);
    }

    [Fact]
    public void после_двух_сбоев_третья_попытка_успешна()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        Order order = NewOrder(1);
        inner.Add(order);
        inner.FailNextCalls(2);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        Assert.Same(order, repository.FindByNumber(1));
    }

    [Fact]
    public void после_двух_сбоев_выполняется_ровно_три_попытки()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.FailNextCalls(2);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        repository.FindByNumber(1);

        Assert.Equal(3, inner.FindCalls);
    }

    // граница: три попытки выдерживают два сбоя, но не три
    [Fact]
    public void три_сбоя_подряд_при_трёх_попытках_приводят_к_отказу()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.Add(NewOrder(1));
        inner.FailNextCalls(3);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        Assert.Throws<RepositoryUnavailableException>(() => repository.FindByNumber(1));
    }

    [Fact]
    public void при_постоянном_сбое_число_попыток_ограничено()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(100);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        Record.Exception(() => repository.FindByNumber(1));

        Assert.Equal(3, inner.FindCalls);
    }

    [Fact]
    public void одна_попытка_означает_отсутствие_повторов()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        OrderRepository repository = new RetryingOrderRepository(inner, 1);

        Assert.Throws<RepositoryUnavailableException>(() => repository.FindByNumber(1));
    }

    // ----- повторяются только сбои связи -----

    [Fact]
    public void другая_ошибка_пробрасывается_сразу()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailWith(new InvalidOperationException("Другая ошибка"));
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        Assert.Throws<InvalidOperationException>(() => repository.FindByNumber(1));
    }

    [Fact]
    public void другая_ошибка_не_повторяется()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailWith(new InvalidOperationException("Другая ошибка"));
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        Record.Exception(() => repository.FindByNumber(1));

        Assert.Equal(1, inner.FindCalls);
    }

    // ----- остальные операции -----

    [Fact]
    public void сохранение_после_сбоя_повторяется()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        repository.Save(NewOrder(1));

        Assert.Equal(2, inner.SaveCalls);
    }

    [Fact]
    public void получение_всех_заказов_после_сбоя_повторяется()
    {
        ScriptedOrderRepository inner = new ScriptedOrderRepository();
        inner.FailNextCalls(1);
        OrderRepository repository = new RetryingOrderRepository(inner, 3);

        repository.GetAll();

        Assert.Equal(2, inner.GetAllCalls);
    }

    // ----- защита конструктора -----

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void нулевое_или_отрицательное_число_попыток_отклоняется(int attempts)
    {
        Assert.Throws<ArgumentException>(() => new RetryingOrderRepository(new ScriptedOrderRepository(), attempts));
    }

    [Fact]
    public void повтор_без_вложенного_репозитория_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new RetryingOrderRepository(null!, 3));
    }
}
