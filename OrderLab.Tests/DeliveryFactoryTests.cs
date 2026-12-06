using Xunit;

namespace OrderLab.Tests;

// Задание 2 (ЛР4). Фабрика доставки с реестром разновидностей.
public class DeliveryFactoryTests
{
    private static DeliveryOptions Options()
    {
        return new DeliveryOptions(250.0, 600.0, "Пункт выдачи, ул. Тверская, 7");
    }

    // тестовая разновидность: показывает, что новый способ добавляется БЕЗ правки фабрики
    private sealed class TestPostamatDelivery : Delivery
    {
        public TestPostamatDelivery() : base(0.0, 0.0)
        {
        }

        public override string GetMethodName()
        {
            return "Тестовый постамат";
        }

        protected override int CalculateTermDays()
        {
            return 1;
        }
    }

    [Fact]
    public void способ_курьер_создаёт_курьерскую_доставку()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create("courier", Options());

        Assert.IsType<CourierDelivery>(delivery);
    }

    [Fact]
    public void способ_самовывоз_создаёт_самовывоз()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create("pickup", Options());

        Assert.IsType<PickupDelivery>(delivery);
    }

    [Fact]
    public void способ_почта_создаёт_почтовую_доставку()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create("post", Options());

        Assert.IsType<PostDelivery>(delivery);
    }

    [Theory]
    [InlineData("COURIER")]
    [InlineData("Courier")]
    [InlineData("courier")]
    public void название_способа_не_зависит_от_регистра(string method)
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create(method, Options());

        Assert.IsType<CourierDelivery>(delivery);
    }

    [Fact]
    public void параметры_стоимости_передаются_в_созданную_доставку()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create("courier", Options());

        Assert.Equal(250.0, delivery.Cost);
    }

    [Fact]
    public void параметры_расстояния_влияют_на_срок_созданной_доставки()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Delivery delivery = factory.Create("courier", Options());   // 600 км, 300 км в день

        Assert.Equal(2, delivery.GetTermDays());
    }

    // ----- неизвестная разновидность -----

    [Fact]
    public void неизвестный_способ_доставки_отклоняется()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentException>(() => factory.Create("drone", Options()));
    }

    [Fact]
    public void сообщение_об_неизвестном_способе_содержит_запрошенное_название()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Exception? error = Record.Exception(() => factory.Create("drone", Options()));

        Assert.Contains("drone", error!.Message);
    }

    [Fact]
    public void сообщение_об_неизвестном_способе_перечисляет_доступные_способы()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Exception? error = Record.Exception(() => factory.Create("drone", Options()));

        Assert.Contains("courier", error!.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void пустой_способ_доставки_отклоняется(string method)
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentException>(() => factory.Create(method, Options()));
    }

    [Fact]
    public void способ_доставки_null_отклоняется()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentException>(() => factory.Create(null!, Options()));
    }

    [Fact]
    public void запрос_без_параметров_отклоняется()
    {
        DeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentNullException>(() => factory.Create("courier", null!));
    }

    // ----- расширение: новая разновидность без правки фабрики -----

    [Fact]
    public void новый_способ_регистрируется_и_создаётся_без_правки_фабрики()
    {
        RegistryDeliveryFactory factory = new RegistryDeliveryFactory();
        factory.Register("postamat", options => new TestPostamatDelivery());

        Delivery delivery = factory.Create("postamat", Options());

        Assert.IsType<TestPostamatDelivery>(delivery);
    }

    [Fact]
    public void повторная_регистрация_способа_отклоняется()
    {
        RegistryDeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentException>(() =>
            factory.Register("courier", options => new TestPostamatDelivery()));
    }

    [Fact]
    public void регистрация_с_пустым_названием_отклоняется()
    {
        RegistryDeliveryFactory factory = new RegistryDeliveryFactory();

        Assert.Throws<ArgumentException>(() =>
            factory.Register("  ", options => new TestPostamatDelivery()));
    }
}
