using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 1 (ЛР5). Адаптер к чужому API службы доставки.
// Чужой API подменён заглушкой StubExternalDeliveryApi: тест проверяет, что именно адаптер передал и вернул.
public class ExternalDeliveryAdapterTests
{
    private static ShippingAddress NewAddress()
    {
        return new ShippingAddress("Москва", "Ленина", "1");
    }

    // ----- преобразование формата адреса -----

    [Fact]
    public void адрес_передаётся_чужому_api_одной_строкой_в_его_формате()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.Ship(NewAddress(), 10.0);

        Assert.Equal("1 Ленина, Москва", api.LastAddressLine);
    }

    [Fact]
    public void адрес_при_расчёте_стоимости_тоже_передаётся_одной_строкой()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.Quote(new ShippingAddress("Казань", "Баумана", "5"), 10.0);

        Assert.Equal("5 Баумана, Казань", api.LastAddressLine);
    }

    // ----- преобразование единиц: килограммы в фунты -----

    [Fact]
    public void вес_отправления_передаётся_в_фунтах()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.Ship(NewAddress(), 10.0);

        Assert.Equal(22.0462, api.LastWeightPounds, 4);   // 10 кг = 22,0462 фунта
    }

    [Fact]
    public void вес_при_расчёте_стоимости_передаётся_в_фунтах()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.Quote(NewAddress(), 1.0);

        Assert.Equal(2.20462, api.LastWeightPounds, 5);   // 1 кг = 2,20462 фунта
    }

    [Fact]
    public void нулевой_вес_остаётся_нулевым()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.Quote(NewAddress(), 0.0);

        Assert.Equal(0.0, api.LastWeightPounds);
    }

    // ----- результаты чужого API возвращаются клиенту -----

    [Fact]
    public void номер_отправления_берётся_из_ответа_чужого_api()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { Tracking = "EX-0042" };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        string tracking = adapter.Ship(NewAddress(), 10.0);

        Assert.Equal("EX-0042", tracking);
    }

    [Fact]
    public void стоимость_берётся_из_ответа_чужого_api()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { Price = 777.5 };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        double price = adapter.Quote(NewAddress(), 10.0);

        Assert.Equal(777.5, price);
    }

    [Fact]
    public void номер_отправления_передаётся_чужому_api_при_запросе_статуса()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi();
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        adapter.GetStatus("EX-0007");

        Assert.Equal("EX-0007", api.LastTrackingNumber);
    }

    // ----- преобразование числовых кодов статуса в перечисление -----

    [Theory]
    [InlineData(ExternalDeliveryCodes.StatusAccepted, ShipmentStatus.Accepted)]
    [InlineData(ExternalDeliveryCodes.StatusInTransit, ShipmentStatus.InTransit)]
    [InlineData(ExternalDeliveryCodes.StatusDelivered, ShipmentStatus.Delivered)]
    [InlineData(ExternalDeliveryCodes.StatusFailed, ShipmentStatus.Failed)]
    public void числовой_код_статуса_превращается_в_перечисление(int statusCode, ShipmentStatus expected)
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { StatusCode = statusCode };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Assert.Equal(expected, adapter.GetStatus("EX-0001"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(99)]
    [InlineData(-1)]
    public void неизвестный_код_статуса_отклоняется(int statusCode)
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { StatusCode = statusCode };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Assert.Throws<DeliveryException>(() => adapter.GetStatus("EX-0001"));
    }

    // ----- преобразование кодов ответа в исключения -----

    [Fact]
    public void код_неверного_адреса_превращается_в_исключение_доставки()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.InvalidAddress };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.Ship(NewAddress(), 10.0));

        Assert.IsType<DeliveryException>(error);
    }

    [Fact]
    public void сообщение_о_неверном_адресе_называет_причину()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.InvalidAddress };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.Ship(NewAddress(), 10.0));

        Assert.Contains("Адрес", error!.Message);
    }

    [Fact]
    public void код_превышения_веса_превращается_в_исключение_доставки()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.TooHeavy };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.Ship(NewAddress(), 10.0));

        Assert.IsType<DeliveryException>(error);
    }

    [Fact]
    public void сообщение_о_превышении_веса_называет_причину()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.TooHeavy };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.Ship(NewAddress(), 10.0));

        Assert.Contains("вес", error!.Message);
    }

    [Fact]
    public void код_недоступности_службы_превращается_в_отдельное_исключение()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.ServiceUnavailable };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Assert.Throws<DeliveryUnavailableException>(() => adapter.Ship(NewAddress(), 10.0));
    }

    [Fact]
    public void код_неизвестного_отправления_превращается_в_исключение_доставки()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.UnknownShipment };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.GetStatus("EX-9999"));

        Assert.IsType<DeliveryException>(error);
    }

    [Fact]
    public void сообщение_о_неизвестном_отправлении_называет_причину()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.UnknownShipment };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.GetStatus("EX-9999"));

        Assert.Contains("не найдено", error!.Message);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(99)]
    [InlineData(-1)]
    public void неизвестный_код_ответа_превращается_в_исключение_доставки(int responseCode)
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = responseCode };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Exception? error = Record.Exception(() => adapter.Quote(NewAddress(), 10.0));

        Assert.IsType<DeliveryException>(error);
    }

    [Fact]
    public void отказ_службы_при_расчёте_стоимости_превращается_в_исключение()
    {
        StubExternalDeliveryApi api = new StubExternalDeliveryApi { ResponseCode = ExternalDeliveryCodes.TooHeavy };
        DeliveryProvider adapter = new ExternalDeliveryAdapter(api);

        Assert.Throws<DeliveryException>(() => adapter.Quote(NewAddress(), 10.0));
    }

    // ----- защита аргументов -----

    [Fact]
    public void адаптер_без_чужого_api_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new ExternalDeliveryAdapter(null!));
    }

    [Fact]
    public void отправление_без_адреса_отклоняется()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new StubExternalDeliveryApi());

        Assert.Throws<ArgumentNullException>(() => adapter.Ship(null!, 10.0));
    }

    [Fact]
    public void расчёт_стоимости_без_адреса_отклоняется()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new StubExternalDeliveryApi());

        Assert.Throws<ArgumentNullException>(() => adapter.Quote(null!, 10.0));
    }

    // ----- адаптер вместе с имитацией настоящей службы -----

    [Fact]
    public void имитация_службы_выдаёт_номер_отправления_через_адаптер()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());

        Assert.Equal("EX-0001", adapter.Ship(NewAddress(), 10.0));
    }

    [Fact]
    public void новое_отправление_через_адаптер_имеет_статус_принято()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());
        string tracking = adapter.Ship(NewAddress(), 10.0);

        Assert.Equal(ShipmentStatus.Accepted, adapter.GetStatus(tracking));
    }

    [Fact]
    public void стоимость_десяти_килограммов_считается_по_тарифу_поставщика()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());

        // 10 кг = 22,0462 фунта; тариф 100 руб. плюс 15 руб. за фунт
        Assert.Equal(430.69, adapter.Quote(NewAddress(), 10.0), 2);
    }

    // допустимая граница веса: 68 кг (149,9 фунта); первое недопустимое: 69 кг (152,1 фунта)
    [Fact]
    public void посылка_в_68_килограммов_принимается()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());

        Assert.Equal("EX-0001", adapter.Ship(NewAddress(), 68.0));
    }

    [Fact]
    public void посылка_в_69_килограммов_отклоняется()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());

        Assert.Throws<DeliveryException>(() => adapter.Ship(NewAddress(), 69.0));
    }

    [Fact]
    public void статус_неизвестного_отправления_через_имитацию_отклоняется()
    {
        DeliveryProvider adapter = new ExternalDeliveryAdapter(new ExternalDeliveryService());

        Assert.Throws<DeliveryException>(() => adapter.GetStatus("EX-9999"));
    }

    // ----- адрес как значение -----

    [Theory]
    [InlineData("", "Ленина", "1")]
    [InlineData("Москва", "", "1")]
    [InlineData("Москва", "Ленина", "   ")]
    public void адрес_с_пустой_частью_отклоняется(string city, string street, string house)
    {
        Assert.Throws<ArgumentException>(() => new ShippingAddress(city, street, house));
    }

    [Fact]
    public void адрес_проекта_выводится_через_запятую()
    {
        Assert.Equal("Москва, Ленина, 1", NewAddress().ToString());
    }
}
