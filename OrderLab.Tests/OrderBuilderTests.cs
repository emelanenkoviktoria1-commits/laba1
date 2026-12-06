using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 3 (ЛР4). Строитель заказа: сборка корректного объекта, отклонение при отсутствии
// обязательного поля, отклонение при нарушении инварианта.
public class OrderBuilderTests
{
    private static readonly DateTime FixedNow = new DateTime(2026, 3, 1, 10, 0, 0);

    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    private static OrderBuilder NewBuilder(OrderNumberGenerator numbers)
    {
        return new OrderBuilder(numbers, new FixedTimeSource(FixedNow), new RegistryDeliveryFactory());
    }

    // строитель со всеми обязательными полями: две клавиатуры по 1500 рублей
    private static OrderBuilder CompleteBuilder(OrderNumberGenerator numbers)
    {
        return NewBuilder(numbers)
            .WithCustomer(NewCustomer())
            .AddLine("Клавиатура", 2, 1500.0)
            .WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""));
    }

    // ----- сборка корректного заказа -----

    [Fact]
    public void собранный_заказ_получает_номер_от_генератора()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Equal(5, order.Number);
    }

    [Fact]
    public void собранный_заказ_получает_время_создания_от_источника_времени()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Equal(FixedNow, order.CreatedAt);
    }

    [Fact]
    public void сумма_собранного_заказа_равна_сумме_позиций()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Equal(3000.0, order.Sum);   // 2 x 1500
    }

    [Fact]
    public void собранный_заказ_получает_адрес()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Equal("г. Казань, ул. Баумана, 5", order.Address);
    }

    [Fact]
    public void собранный_заказ_получает_доставку_от_фабрики()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.IsType<CourierDelivery>(order.Delivery);
    }

    [Fact]
    public void собранный_заказ_новый()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Equal(OrderStatus.New, order.Status);
    }

    [Fact]
    public void необязательные_поля_без_значения_остаются_пустыми()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).Build();

        Assert.Null(order.PromoCode);
    }

    [Fact]
    public void промокод_попадает_в_заказ()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithPromoCode("NEWYEAR").Build();

        Assert.Equal("NEWYEAR", order.PromoCode);
    }

    [Fact]
    public void комментарий_попадает_в_заказ()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithComment("Позвонить за час").Build();

        Assert.Equal("Позвонить за час", order.Comment);
    }

    // ----- обязательные поля -----

    [Fact]
    public void заказ_без_заказчика_не_создаётся()
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5))
            .AddLine("Клавиатура", 2, 1500.0)
            .WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""));

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void заказ_без_позиций_не_создаётся()
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5))
            .WithCustomer(NewCustomer())
            .WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""));

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void сообщение_об_отсутствии_позиций_называет_причину()
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5))
            .WithCustomer(NewCustomer())
            .WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""));

        Exception? error = Record.Exception(() => builder.Build());

        Assert.Contains("позиций", error!.Message);
    }

    [Fact]
    public void заказ_без_адреса_не_создаётся()
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5))
            .WithCustomer(NewCustomer())
            .AddLine("Клавиатура", 2, 1500.0)
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""));

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void заказ_с_адресом_из_пробелов_не_создаётся()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithAddress("   ");

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void заказ_без_способа_доставки_не_создаётся()
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5))
            .WithCustomer(NewCustomer())
            .AddLine("Клавиатура", 2, 1500.0)
            .WithAddress("г. Казань, ул. Баумана, 5");

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    // ----- инварианты -----

    [Theory]
    [InlineData("AB")]                      // короче трёх символов
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]   // 21 символ
    [InlineData("NEW YEAR")]                // пробел
    [InlineData("NEWYEAR!")]                // знак
    [InlineData("ПРОМО1")]                  // кириллица
    public void недопустимый_промокод_отклоняется(string promoCode)
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithPromoCode(promoCode);

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    // допустимые границы длины промокода: 3 и 20 символов
    [Fact]
    public void промокод_из_трёх_символов_допустим()
    {
        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithPromoCode("ABC").Build();

        Assert.Equal("ABC", order.PromoCode);
    }

    [Fact]
    public void промокод_из_двадцати_символов_допустим()
    {
        string promoCode = new string('A', 20);

        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithPromoCode(promoCode).Build();

        Assert.Equal(promoCode, order.PromoCode);
    }

    // допустимая граница комментария: 200 символов; первое недопустимое: 201
    [Fact]
    public void комментарий_в_двести_символов_допустим()
    {
        string comment = new string('x', 200);

        Order order = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithComment(comment).Build();

        Assert.Equal(comment, order.Comment);
    }

    [Fact]
    public void комментарий_в_двести_один_символ_отклоняется()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithComment(new string('x', 201));

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void позиция_с_нулевым_или_отрицательным_количеством_отклоняется_при_добавлении(int count)
    {
        OrderBuilder builder = NewBuilder(new FixedOrderNumberGenerator(5));

        Assert.Throws<ArgumentException>(() => builder.AddLine("Клавиатура", count, 1500.0));
    }

    [Fact]
    public void неизвестный_способ_доставки_отклоняется_при_сборке()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5))
            .WithDelivery("drone", new DeliveryOptions(0.0, 0.0, ""));

        Assert.Throws<ArgumentException>(() => builder.Build());
    }

    // ----- номер расходуется только при успешной сборке -----

    [Fact]
    public void неудачная_сборка_не_берёт_номер_у_генератора()
    {
        FixedOrderNumberGenerator numbers = new FixedOrderNumberGenerator(5);
        OrderBuilder builder = NewBuilder(numbers).WithCustomer(NewCustomer());   // нет позиций, адреса, доставки

        Record.Exception(() => builder.Build());

        Assert.Equal(0, numbers.CallCount);
    }

    [Fact]
    public void сборка_с_неизвестным_способом_доставки_не_берёт_номер()
    {
        FixedOrderNumberGenerator numbers = new FixedOrderNumberGenerator(5);
        OrderBuilder builder = CompleteBuilder(numbers).WithDelivery("drone", new DeliveryOptions(0.0, 0.0, ""));

        Record.Exception(() => builder.Build());

        Assert.Equal(0, numbers.CallCount);
    }

    [Fact]
    public void сборка_с_недопустимым_промокодом_не_берёт_номер()
    {
        FixedOrderNumberGenerator numbers = new FixedOrderNumberGenerator(5);
        OrderBuilder builder = CompleteBuilder(numbers).WithPromoCode("NEW YEAR");

        Record.Exception(() => builder.Build());

        Assert.Equal(0, numbers.CallCount);
    }

    [Fact]
    public void успешная_сборка_берёт_ровно_один_номер()
    {
        FixedOrderNumberGenerator numbers = new FixedOrderNumberGenerator(5);

        CompleteBuilder(numbers).Build();

        Assert.Equal(1, numbers.CallCount);
    }

    // ----- готовый заказ не зависит от строителя -----

    [Fact]
    public void изменение_строителя_после_сборки_не_меняет_готовый_заказ()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5)).WithComment("до");
        Order order = builder.Build();

        builder.WithComment("после");

        Assert.Equal("до", order.Comment);
    }

    [Fact]
    public void добавление_позиции_в_строитель_после_сборки_не_меняет_готовый_заказ()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5));
        Order order = builder.Build();

        builder.AddLine("Мышь", 1, 800.0);

        Assert.Equal(2, order.GetItemsCount());
    }

    [Fact]
    public void после_сборки_строитель_не_помнит_прежний_заказ()
    {
        OrderBuilder builder = CompleteBuilder(new FixedOrderNumberGenerator(5));
        builder.Build();

        Assert.Throws<InvalidOperationException>(() => builder.Build());   // всё нужно задать заново
    }

    [Fact]
    public void строитель_собирает_два_заказа_с_разными_номерами()
    {
        OrderNumberGenerator numbers = new SequentialOrderNumberGenerator();
        OrderBuilder builder = NewBuilder(numbers);
        Order first = builder
            .WithCustomer(NewCustomer()).AddLine("Клавиатура", 1, 1500.0).WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, "")).Build();

        Order second = builder
            .WithCustomer(NewCustomer()).AddLine("Мышь", 1, 800.0).WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, "")).Build();

        Assert.NotEqual(first.Number, second.Number);
    }

    [Fact]
    public void позиции_второго_заказа_не_включают_позиции_первого()
    {
        OrderNumberGenerator numbers = new SequentialOrderNumberGenerator();
        OrderBuilder builder = NewBuilder(numbers);
        builder
            .WithCustomer(NewCustomer()).AddLine("Клавиатура", 1, 1500.0).WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, "")).Build();

        Order second = builder
            .WithCustomer(NewCustomer()).AddLine("Мышь", 1, 800.0).WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, "")).Build();

        Assert.Equal(800.0, second.Sum);
    }

    // ----- защита конструктора строителя -----

    [Fact]
    public void строитель_без_генератора_номеров_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OrderBuilder(null!, new FixedTimeSource(FixedNow), new RegistryDeliveryFactory()));
    }

    [Fact]
    public void строитель_без_источника_времени_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OrderBuilder(new FixedOrderNumberGenerator(1), null!, new RegistryDeliveryFactory()));
    }

    [Fact]
    public void строитель_без_фабрики_доставки_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OrderBuilder(new FixedOrderNumberGenerator(1), new FixedTimeSource(FixedNow), null!));
    }
}
