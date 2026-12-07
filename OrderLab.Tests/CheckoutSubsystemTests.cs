using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Правила, которые остались в подсистемах (а не в фасаде): проверка позиций, склад, расчёт стоимости, запрос.
public class CheckoutSubsystemTests
{
    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    private static ShippingAddress NewAddress()
    {
        return new ShippingAddress("Москва", "Ленина", "1");
    }

    // ----- проверка позиций -----

    [Fact]
    public void допустимые_позиции_проходят_проверку()
    {
        LineValidator validator = new SimpleLineValidator();

        Exception? error = Record.Exception(() =>
            validator.Validate(new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) }));

        Assert.Null(error);
    }

    [Fact]
    public void заказ_без_позиций_отклоняется_проверкой()
    {
        LineValidator validator = new SimpleLineValidator();

        Assert.Throws<OrderRejectedException>(() => validator.Validate(new LineSpec[0]));
    }

    // допустимая граница: 100 штук; первое недопустимое: 101
    [Fact]
    public void позиция_в_сто_штук_проходит_проверку()
    {
        LineValidator validator = new SimpleLineValidator();

        Exception? error = Record.Exception(() =>
            validator.Validate(new LineSpec[] { new LineSpec("Клавиатура", 100, 1500.0) }));

        Assert.Null(error);
    }

    [Fact]
    public void позиция_в_сто_одну_штуку_отклоняется_проверкой()
    {
        LineValidator validator = new SimpleLineValidator();

        Assert.Throws<OrderRejectedException>(() =>
            validator.Validate(new LineSpec[] { new LineSpec("Клавиатура", 101, 1500.0) }));
    }

    // ----- склад -----

    [Fact]
    public void резерв_уменьшает_остаток()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);

        stock.Reserve(new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) });

        Assert.Equal(3, stock.GetAvailable("Клавиатура"));
    }

    // допустимая граница: резервируется весь остаток; первое недопустимое: на одну штуку больше
    [Fact]
    public void можно_зарезервировать_весь_остаток()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);

        stock.Reserve(new LineSpec[] { new LineSpec("Клавиатура", 5, 1500.0) });

        Assert.Equal(0, stock.GetAvailable("Клавиатура"));
    }

    [Fact]
    public void нельзя_зарезервировать_больше_остатка()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);

        Assert.Throws<OutOfStockException>(() =>
            stock.Reserve(new LineSpec[] { new LineSpec("Клавиатура", 6, 1500.0) }));
    }

    [Fact]
    public void неизвестный_товар_зарезервировать_нельзя()
    {
        InMemoryStock stock = new InMemoryStock();

        Assert.Throws<OutOfStockException>(() =>
            stock.Reserve(new LineSpec[] { new LineSpec("Телевизор", 1, 50000.0) }));
    }

    [Fact]
    public void резерв_не_бывает_частичным()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);
        stock.Add("Мышь", 1);

        Record.Exception(() => stock.Reserve(new LineSpec[]
        {
            new LineSpec("Клавиатура", 2, 1500.0),
            new LineSpec("Мышь", 3, 2000.0)      // мышей не хватает
        }));

        Assert.Equal(5, stock.GetAvailable("Клавиатура"));   // клавиатуры не списаны
    }

    [Fact]
    public void один_товар_в_нескольких_позициях_суммируется_при_проверке_остатка()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);

        Assert.Throws<OutOfStockException>(() => stock.Reserve(new LineSpec[]
        {
            new LineSpec("Клавиатура", 3, 1500.0),
            new LineSpec("Клавиатура", 3, 1500.0)    // вместе 6, а есть 5
        }));
    }

    [Fact]
    public void снятие_резерва_возвращает_товар()
    {
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);
        Reservation reservation = stock.Reserve(new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) });

        stock.Release(reservation);

        Assert.Equal(5, stock.GetAvailable("Клавиатура"));
    }

    [Fact]
    public void остаток_неизвестного_товара_равен_нулю()
    {
        InMemoryStock stock = new InMemoryStock();

        Assert.Equal(0, stock.GetAvailable("Телевизор"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void пополнение_склада_нулевым_или_отрицательным_количеством_отклоняется(int count)
    {
        InMemoryStock stock = new InMemoryStock();

        Assert.Throws<ArgumentException>(() => stock.Add("Клавиатура", count));
    }

    [Fact]
    public void снятие_пустого_резерва_отклоняется()
    {
        InMemoryStock stock = new InMemoryStock();

        Assert.Throws<ArgumentNullException>(() => stock.Release(null!));
    }

    // ----- расчёт стоимости -----

    [Fact]
    public void стоимость_складывается_из_товаров_и_доставки()
    {
        StubDeliveryProvider provider = new StubDeliveryProvider { QuotePrice = 200.0 };
        PriceCalculator calculator = new DeliveryPriceCalculator(provider);

        double total = calculator.Calculate(
            new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) }, NewAddress(), 3.0);

        Assert.Equal(3200.0, total);   // 2 x 1500 + 200
    }

    [Fact]
    public void стоимость_нескольких_позиций_суммируется()
    {
        StubDeliveryProvider provider = new StubDeliveryProvider { QuotePrice = 0.5 };
        PriceCalculator calculator = new DeliveryPriceCalculator(provider);

        double total = calculator.Calculate(new LineSpec[]
        {
            new LineSpec("Клавиатура", 2, 1500.0),
            new LineSpec("Мышь", 1, 2000.0)
        }, NewAddress(), 3.0);

        Assert.Equal(5000.5, total);
    }

    [Fact]
    public void расчёт_стоимости_без_службы_доставки_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new DeliveryPriceCalculator(null!));
    }

    // ----- запрос на оформление -----

    [Fact]
    public void запрос_с_нулевым_весом_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutRequest(
            NewCustomer(), new LineSpec[] { new LineSpec("Клавиатура", 1, 1500.0) }, NewAddress(), 0.0));
    }

    [Fact]
    public void запрос_без_заказчика_отклоняется()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckoutRequest(
            null!, new LineSpec[] { new LineSpec("Клавиатура", 1, 1500.0) }, NewAddress(), 1.0));
    }

    [Fact]
    public void запрос_без_адреса_отклоняется()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckoutRequest(
            NewCustomer(), new LineSpec[] { new LineSpec("Клавиатура", 1, 1500.0) }, null!, 1.0));
    }

    [Fact]
    public void запрос_без_позиций_списка_отклоняется()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckoutRequest(NewCustomer(), null!, NewAddress(), 1.0));
    }

    [Fact]
    public void позиции_запроса_не_меняются_вместе_с_исходным_массивом()
    {
        LineSpec[] source = new LineSpec[] { new LineSpec("Клавиатура", 1, 1500.0) };
        CheckoutRequest request = new CheckoutRequest(NewCustomer(), source, NewAddress(), 1.0);

        source[0] = new LineSpec("Телевизор", 1, 50000.0);

        Assert.Equal("Клавиатура", request.Lines[0].Item);
    }
}
