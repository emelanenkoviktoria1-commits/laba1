using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 4 (ЛР5). Фасад оформления заказа: порядок вызовов подсистем, передача данных,
// поведение при отказе одной из подсистем.
// Подсистемы подменены дублёрами (FacadeFakes), которые записывают свои вызовы в общий список.
public class CheckoutFacadeTests
{
    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    private static CheckoutRequest NewRequest()
    {
        return new CheckoutRequest(
            NewCustomer(),
            new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) },
            new ShippingAddress("Москва", "Ленина", "1"),
            3.0);
    }

    // фасад из дублёров; failure-параметры включают отказ нужной подсистемы
    private static CheckoutFacade NewFacade(
        List<string> calls,
        Exception? validatorFailure = null,
        Exception? priceFailure = null,
        Exception? stockFailure = null,
        Exception? deliveryFailure = null,
        Exception? notifierFailure = null)
    {
        return new CheckoutFacade(
            new FakeLineValidator(calls, validatorFailure),
            new FakePriceCalculator(calls, 3199.0, priceFailure),
            new FakeStockReserver(calls, stockFailure),
            new FakeDeliveryProvider(calls, "EX-0001", deliveryFailure),
            new FakeOrderNotifier(calls, notifierFailure));
    }

    // ----- успешное оформление -----

    [Fact]
    public void фасад_вызывает_подсистемы_в_нужном_порядке()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls);

        facade.PlaceOrder(NewRequest());

        Assert.Equal(new List<string> { "validate", "price", "reserve", "ship", "notify" }, calls);
    }

    [Fact]
    public void результат_содержит_стоимость_от_подсистемы_расчёта()
    {
        CheckoutFacade facade = NewFacade(new List<string>());

        CheckoutResult result = facade.PlaceOrder(NewRequest());

        Assert.Equal(3199.0, result.Total);
    }

    [Fact]
    public void результат_содержит_номер_отправления_от_службы_доставки()
    {
        CheckoutFacade facade = NewFacade(new List<string>());

        CheckoutResult result = facade.PlaceOrder(NewRequest());

        Assert.Equal("EX-0001", result.TrackingId);
    }

    [Fact]
    public void при_успехе_уведомление_отправлено()
    {
        CheckoutFacade facade = NewFacade(new List<string>());

        CheckoutResult result = facade.PlaceOrder(NewRequest());

        Assert.True(result.NotificationSent);
    }

    [Fact]
    public void при_успехе_резерв_не_снимается()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls);

        facade.PlaceOrder(NewRequest());

        Assert.DoesNotContain("release", calls);
    }

    // ----- отказ подсистемы: ничего лишнего не вызывается и ничего не остаётся -----

    [Fact]
    public void отказ_проверки_позиций_пробрасывается_клиенту()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, validatorFailure: new OrderRejectedException("нет позиций"));

        Assert.Throws<OrderRejectedException>(() => facade.PlaceOrder(NewRequest()));
    }

    [Fact]
    public void после_отказа_проверки_остальные_подсистемы_не_вызываются()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, validatorFailure: new OrderRejectedException("нет позиций"));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));

        Assert.Equal(new List<string> { "validate" }, calls);
    }

    [Fact]
    public void после_отказа_расчёта_резерв_и_доставка_не_выполняются()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, priceFailure: new DeliveryException("тариф недоступен"));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));

        Assert.Equal(new List<string> { "validate", "price" }, calls);
    }

    [Fact]
    public void отказ_склада_пробрасывается_клиенту()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, stockFailure: new OutOfStockException("нет товара"));

        Assert.Throws<OutOfStockException>(() => facade.PlaceOrder(NewRequest()));
    }

    [Fact]
    public void после_отказа_склада_доставка_и_уведомление_не_выполняются()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, stockFailure: new OutOfStockException("нет товара"));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));

        Assert.Equal(new List<string> { "validate", "price", "reserve" }, calls);
    }

    // ----- отказ доставки после резерва: резерв снимается -----

    [Fact]
    public void отказ_доставки_пробрасывается_клиенту()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, deliveryFailure: new DeliveryException("адрес не принят"));

        Assert.Throws<DeliveryException>(() => facade.PlaceOrder(NewRequest()));
    }

    [Fact]
    public void при_отказе_доставки_резерв_снимается()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, deliveryFailure: new DeliveryException("адрес не принят"));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));

        Assert.Equal(new List<string> { "validate", "price", "reserve", "ship", "release" }, calls);
    }

    [Fact]
    public void при_отказе_доставки_уведомление_не_отправляется()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, deliveryFailure: new DeliveryException("адрес не принят"));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));

        Assert.DoesNotContain("notify", calls);
    }

    // ----- отказ уведомления: заказ уже оформлен -----

    [Fact]
    public void сбой_уведомления_не_отменяет_оформление()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, notifierFailure: new NotificationException("почта недоступна"));

        CheckoutResult result = facade.PlaceOrder(NewRequest());

        Assert.Equal("EX-0001", result.TrackingId);
    }

    [Fact]
    public void сбой_уведомления_отражается_в_результате()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, notifierFailure: new NotificationException("почта недоступна"));

        CheckoutResult result = facade.PlaceOrder(NewRequest());

        Assert.False(result.NotificationSent);
    }

    [Fact]
    public void сбой_уведомления_не_снимает_резерв()
    {
        List<string> calls = new List<string>();
        CheckoutFacade facade = NewFacade(calls, notifierFailure: new NotificationException("почта недоступна"));

        facade.PlaceOrder(NewRequest());

        Assert.DoesNotContain("release", calls);
    }

    // ----- защита аргументов -----

    [Fact]
    public void оформление_без_запроса_отклоняется()
    {
        CheckoutFacade facade = NewFacade(new List<string>());

        Assert.Throws<ArgumentNullException>(() => facade.PlaceOrder(null!));
    }

    [Fact]
    public void фасад_без_проверки_позиций_не_создаётся()
    {
        List<string> calls = new List<string>();

        Assert.Throws<ArgumentNullException>(() => new CheckoutFacade(
            null!, new FakePriceCalculator(calls, 1.0), new FakeStockReserver(calls),
            new FakeDeliveryProvider(calls, "T"), new FakeOrderNotifier(calls)));
    }

    [Fact]
    public void фасад_без_расчёта_стоимости_не_создаётся()
    {
        List<string> calls = new List<string>();

        Assert.Throws<ArgumentNullException>(() => new CheckoutFacade(
            new FakeLineValidator(calls), null!, new FakeStockReserver(calls),
            new FakeDeliveryProvider(calls, "T"), new FakeOrderNotifier(calls)));
    }

    [Fact]
    public void фасад_без_склада_не_создаётся()
    {
        List<string> calls = new List<string>();

        Assert.Throws<ArgumentNullException>(() => new CheckoutFacade(
            new FakeLineValidator(calls), new FakePriceCalculator(calls, 1.0), null!,
            new FakeDeliveryProvider(calls, "T"), new FakeOrderNotifier(calls)));
    }

    [Fact]
    public void фасад_без_службы_доставки_не_создаётся()
    {
        List<string> calls = new List<string>();

        Assert.Throws<ArgumentNullException>(() => new CheckoutFacade(
            new FakeLineValidator(calls), new FakePriceCalculator(calls, 1.0), new FakeStockReserver(calls),
            null!, new FakeOrderNotifier(calls)));
    }

    [Fact]
    public void фасад_без_уведомлений_не_создаётся()
    {
        List<string> calls = new List<string>();

        Assert.Throws<ArgumentNullException>(() => new CheckoutFacade(
            new FakeLineValidator(calls), new FakePriceCalculator(calls, 1.0), new FakeStockReserver(calls),
            new FakeDeliveryProvider(calls, "T"), null!));
    }

    // ----- настоящий склад: данные не остаются в промежуточном состоянии -----

    [Fact]
    public void после_отказа_доставки_остаток_на_складе_восстанавливается()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);
        List<string> calls = new List<string>();
        CheckoutFacade facade = new CheckoutFacade(
            new SimpleLineValidator(),
            new FakePriceCalculator(calls, 3199.0),
            stock,
            new FakeDeliveryProvider(calls, "EX-0001", new DeliveryException("адрес не принят")),
            new FakeOrderNotifier(calls));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));   // заказ 2 клавиатуры

        Assert.Equal(5, stock.GetAvailable("Клавиатура"));
    }

    [Fact]
    public void после_успешного_оформления_остаток_на_складе_уменьшается()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);
        List<string> calls = new List<string>();
        CheckoutFacade facade = new CheckoutFacade(
            new SimpleLineValidator(),
            new FakePriceCalculator(calls, 3199.0),
            stock,
            new FakeDeliveryProvider(calls, "EX-0001"),
            new FakeOrderNotifier(calls));

        facade.PlaceOrder(NewRequest());

        Assert.Equal(3, stock.GetAvailable("Клавиатура"));
    }

    [Fact]
    public void при_нехватке_товара_остаток_на_складе_не_меняется()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 1);
        List<string> calls = new List<string>();
        CheckoutFacade facade = new CheckoutFacade(
            new SimpleLineValidator(),
            new FakePriceCalculator(calls, 3199.0),
            stock,
            new FakeDeliveryProvider(calls, "EX-0001"),
            new FakeOrderNotifier(calls));

        Record.Exception(() => facade.PlaceOrder(NewRequest()));   // нужно 2, есть 1

        Assert.Equal(1, stock.GetAvailable("Клавиатура"));
    }

    // ----- сценарий в обход фасада: подсистемы доступны напрямую -----

    [Fact]
    public void клиент_может_обратиться_к_складу_напрямую_минуя_фасад()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Мышь", 4);

        Reservation reservation = stock.Reserve(new LineSpec[] { new LineSpec("Мышь", 1, 2000.0) });

        Assert.Equal(3, stock.GetAvailable("Мышь"));
    }

    [Fact]
    public void клиент_может_снять_резерв_напрямую_минуя_фасад()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Мышь", 4);
        Reservation reservation = stock.Reserve(new LineSpec[] { new LineSpec("Мышь", 1, 2000.0) });

        stock.Release(reservation);

        Assert.Equal(4, stock.GetAvailable("Мышь"));
    }
}
