using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 4 (ЛР4). Прототип: шаблон повторного заказа. Образец копируется,
// меняются только номер, дата и адрес; копия независима от образца.
public class OrderPrototypeTests
{
    private static readonly DateTime SampleDate = new DateTime(2026, 3, 1, 10, 0, 0);
    private static readonly DateTime RepeatDate = new DateTime(2026, 4, 1, 9, 0, 0);
    private const string RepeatAddress = "г. Самара, ул. Мира, 10";

    // образец: ноутбук 1 x 60000 и мышь 2 x 1500, итого 63000, три товара
    private static Order NewSample()
    {
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        OrderBuilder builder = new OrderBuilder(
            new FixedOrderNumberGenerator(1), new FixedTimeSource(SampleDate), new RegistryDeliveryFactory());

        return builder
            .WithCustomer(customer)
            .AddLine("Ноутбук", 1, 60000.0)
            .AddLine("Мышь", 2, 1500.0)
            .WithAddress("г. Москва, ул. Ленина, 1")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""))
            .WithPromoCode("NEWYEAR")
            .WithComment("Позвонить за час")
            .Build();
    }

    // ----- что меняется -----

    [Fact]
    public void копия_получает_новый_номер()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(9, copy.Number);
    }

    [Fact]
    public void копия_получает_новую_дату()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(RepeatDate, copy.CreatedAt);
    }

    [Fact]
    public void копия_получает_новый_адрес()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(RepeatAddress, copy.Address);
    }

    // ----- что остаётся прежним -----

    [Fact]
    public void копия_сохраняет_заказчика_образца()
    {
        Order sample = NewSample();

        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Same(sample.Customer, copy.Customer);
    }

    [Fact]
    public void копия_сохраняет_позиции_образца()
    {
        Order sample = NewSample();

        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(sample.GetLinesInfo(), copy.GetLinesInfo());
    }

    [Fact]
    public void копия_сохраняет_сумму_образца()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(63000.0, copy.Sum);
    }

    [Fact]
    public void копия_сохраняет_промокод_образца()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal("NEWYEAR", copy.PromoCode);
    }

    [Fact]
    public void копия_сохраняет_комментарий_образца()
    {
        Order copy = NewSample().CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal("Позвонить за час", copy.Comment);
    }

    // доставка неизменяема, поэтому копия делит её с образцом: глубокое копирование не нужно
    [Fact]
    public void копия_делит_неизменяемую_доставку_с_образцом()
    {
        Order sample = NewSample();

        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Same(sample.Delivery, copy.Delivery);
    }

    // ----- состояние копии новое -----

    [Fact]
    public void копия_оплаченного_образца_имеет_статус_новый()
    {
        Order sample = NewSample();
        sample.Pay();

        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(OrderStatus.New, copy.Status);
    }

    [Fact]
    public void скидка_образца_не_переносится_в_копию()
    {
        Order sample = NewSample();
        sample.ApplyDiscount(10);   // 63000 -> 56700

        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        Assert.Equal(63000.0, copy.Sum);
    }

    // ----- независимость копии: изменение копии не меняет образец -----

    [Fact]
    public void добавление_позиции_в_копию_не_меняет_сумму_образца()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.AddLine("Коврик", 1, 300.0);

        Assert.Equal(63000.0, sample.Sum);
    }

    [Fact]
    public void добавление_позиции_в_копию_не_меняет_число_товаров_образца()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.AddLine("Коврик", 1, 300.0);

        Assert.Equal(3, sample.GetItemsCount());
    }

    [Fact]
    public void добавление_позиции_в_копию_не_меняет_описание_позиций_образца()
    {
        Order sample = NewSample();
        string[] before = sample.GetLinesInfo();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.AddLine("Коврик", 1, 300.0);

        Assert.Equal(before, sample.GetLinesInfo());
    }

    [Fact]
    public void добавление_позиции_в_образец_не_меняет_копию()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        sample.AddLine("Коврик", 1, 300.0);

        Assert.Equal(63000.0, copy.Sum);
    }

    [Fact]
    public void скидка_в_копии_не_меняет_образец()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.ApplyDiscount(10);

        Assert.Equal(63000.0, sample.Sum);
    }

    [Fact]
    public void оплата_копии_не_меняет_статус_образца()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.Pay();

        Assert.Equal(OrderStatus.New, sample.Status);
    }

    // правила скидок копируются списком: у копии свой список, элементы общие и неизменяемые
    [Fact]
    public void правила_скидок_образца_действуют_в_копии()
    {
        Order sample = NewSample();
        sample.AddDiscountRule(new PercentDiscount(10));
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.ApplyDiscountRules();

        Assert.Equal(56700.0, copy.Sum);   // 63000 - 10 %
    }

    [Fact]
    public void применение_правил_в_копии_не_меняет_образец()
    {
        Order sample = NewSample();
        sample.AddDiscountRule(new PercentDiscount(10));
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);

        copy.ApplyDiscountRules();

        Assert.Equal(63000.0, sample.Sum);
    }

    [Fact]
    public void правило_добавленное_в_копию_не_действует_в_образце()
    {
        Order sample = NewSample();
        Order copy = sample.CreateRepeat(9, RepeatDate, RepeatAddress);
        copy.AddDiscountRule(new PercentDiscount(10));

        sample.ApplyDiscountRules();

        Assert.Equal(63000.0, sample.Sum);
    }

    // ----- отказы -----

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void копия_с_нулевым_или_отрицательным_номером_отклоняется(int number)
    {
        Order sample = NewSample();

        Assert.Throws<ArgumentException>(() => sample.CreateRepeat(number, RepeatDate, RepeatAddress));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void копия_с_пустым_адресом_отклоняется(string address)
    {
        Order sample = NewSample();

        Assert.Throws<ArgumentException>(() => sample.CreateRepeat(9, RepeatDate, address));
    }

    [Fact]
    public void образец_без_позиций_повторить_нельзя()
    {
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        Order sample = new Order(1, customer, 500.0);   // заказ только с суммой, без позиций

        Assert.Throws<InvalidOperationException>(() => sample.CreateRepeat(9, RepeatDate, RepeatAddress));
    }
}
