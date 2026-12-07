using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Задание 5 (ЛР5). Заместитель с кешем: расчёт стоимости доставки по паре «адрес - вес».
// Проверяются: обращения к источнику до и после кеширования, срок годности, размер, правила сброса.
public class CachingDeliveryProviderTests
{
    private static readonly DateTime Start = new DateTime(2026, 5, 1, 12, 0, 0);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private static ShippingAddress Address(string house)
    {
        return new ShippingAddress("Москва", "Ленина", house);
    }

    private static CachingDeliveryProvider NewProxy(StubDeliveryProvider inner, ManualTimeSource time, int maxEntries)
    {
        return new CachingDeliveryProvider(inner, time, Lifetime, maxEntries);
    }

    // ----- обращения к источнику: без кеша и с кешем -----

    [Fact]
    public void без_кеша_каждый_запрос_идёт_в_источник()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();

        for (int i = 0; i < 100; i++)
            inner.Quote(Address("1"), 10.0);

        Assert.Equal(100, inner.QuoteCalls);
    }

    [Fact]
    public void с_кешем_сто_одинаковых_запросов_дают_одно_обращение_к_источнику()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        for (int i = 0; i < 100; i++)
            proxy.Quote(Address("1"), 10.0);

        Assert.Equal(1, inner.QuoteCalls);
    }

    [Fact]
    public void с_кешем_сто_запросов_по_пяти_парам_дают_пять_обращений_к_источнику()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        for (int i = 0; i < 100; i++)
            proxy.Quote(Address((i % 5).ToString()), 10.0);

        Assert.Equal(5, inner.QuoteCalls);
    }

    [Fact]
    public void кеш_возвращает_ту_же_цену_что_источник()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuotePrice = 321.5 };
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);
        proxy.Quote(Address("1"), 10.0);

        Assert.Equal(321.5, proxy.Quote(Address("1"), 10.0));
    }

    // ----- ключ кеша: пара «адрес - вес» -----

    [Fact]
    public void равные_по_значению_адреса_используют_общую_запись_кеша()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        proxy.Quote(new ShippingAddress("Москва", "Ленина", "1"), 10.0);
        proxy.Quote(new ShippingAddress("Москва", "Ленина", "1"), 10.0);   // другой объект с теми же значениями

        Assert.Equal(1, inner.QuoteCalls);
    }

    [Fact]
    public void другой_вес_даёт_отдельную_запись_кеша()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        proxy.Quote(Address("1"), 10.0);
        proxy.Quote(Address("1"), 11.0);

        Assert.Equal(2, inner.QuoteCalls);
    }

    [Fact]
    public void другой_адрес_даёт_отдельную_запись_кеша()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        proxy.Quote(Address("1"), 10.0);
        proxy.Quote(Address("2"), 10.0);

        Assert.Equal(2, inner.QuoteCalls);
    }

    // ----- срок годности -----

    [Fact]
    public void в_пределах_срока_годности_возвращается_прежняя_цена()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuotePrice = 100.0 };
        ManualTimeSource time = new ManualTimeSource(Start);
        DeliveryProvider proxy = NewProxy(inner, time, 10);
        proxy.Quote(Address("1"), 10.0);
        inner.QuotePrice = 999.0;                       // тариф изменился
        time.Advance(Lifetime - TimeSpan.FromTicks(1));

        Assert.Equal(100.0, proxy.Quote(Address("1"), 10.0));
    }

    [Fact]
    public void по_истечении_срока_годности_цена_запрашивается_заново()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuotePrice = 100.0 };
        ManualTimeSource time = new ManualTimeSource(Start);
        DeliveryProvider proxy = NewProxy(inner, time, 10);
        proxy.Quote(Address("1"), 10.0);
        inner.QuotePrice = 999.0;
        time.Advance(Lifetime);

        Assert.Equal(999.0, proxy.Quote(Address("1"), 10.0));
    }

    [Fact]
    public void по_истечении_срока_годности_идёт_новое_обращение_к_источнику()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        ManualTimeSource time = new ManualTimeSource(Start);
        DeliveryProvider proxy = NewProxy(inner, time, 10);
        proxy.Quote(Address("1"), 10.0);
        time.Advance(Lifetime);

        proxy.Quote(Address("1"), 10.0);

        Assert.Equal(2, inner.QuoteCalls);
    }

    // ----- правило сброса -----

    [Fact]
    public void после_сброса_цена_запрашивается_заново()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuotePrice = 100.0 };
        CachingDeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);
        proxy.Quote(Address("1"), 10.0);
        inner.QuotePrice = 999.0;

        proxy.Invalidate();

        Assert.Equal(999.0, proxy.Quote(Address("1"), 10.0));
    }

    [Fact]
    public void после_сброса_идёт_новое_обращение_к_источнику()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        CachingDeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);
        proxy.Quote(Address("1"), 10.0);

        proxy.Invalidate();
        proxy.Quote(Address("1"), 10.0);

        Assert.Equal(2, inner.QuoteCalls);
    }

    // ----- ограничение размера -----

    [Fact]
    public void при_переполнении_кеша_самая_старая_пара_запрашивается_заново()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        ManualTimeSource time = new ManualTimeSource(Start);
        DeliveryProvider proxy = NewProxy(inner, time, 2);
        proxy.Quote(Address("1"), 10.0);
        time.Advance(TimeSpan.FromSeconds(1));
        proxy.Quote(Address("2"), 10.0);
        time.Advance(TimeSpan.FromSeconds(1));
        proxy.Quote(Address("3"), 10.0);      // кеш на две пары: вытеснена первая

        proxy.Quote(Address("1"), 10.0);

        Assert.Equal(4, inner.QuoteCalls);
    }

    [Fact]
    public void при_переполнении_кеша_новая_пара_остаётся_в_кеше()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        ManualTimeSource time = new ManualTimeSource(Start);
        DeliveryProvider proxy = NewProxy(inner, time, 2);
        proxy.Quote(Address("1"), 10.0);
        time.Advance(TimeSpan.FromSeconds(1));
        proxy.Quote(Address("2"), 10.0);
        time.Advance(TimeSpan.FromSeconds(1));
        proxy.Quote(Address("3"), 10.0);

        proxy.Quote(Address("3"), 10.0);

        Assert.Equal(3, inner.QuoteCalls);
    }

    // ----- ошибки не кешируются -----

    [Fact]
    public void отказ_источника_пробрасывается()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuoteFailure = new DeliveryUnavailableException("недоступна") };
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        Assert.Throws<DeliveryUnavailableException>(() => proxy.Quote(Address("1"), 10.0));
    }

    [Fact]
    public void после_отказа_источника_следующий_запрос_идёт_в_источник()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { QuotePrice = 123.0 };
        inner.QuoteFailure = new DeliveryUnavailableException("недоступна");
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);
        Record.Exception(() => proxy.Quote(Address("1"), 10.0));
        inner.QuoteFailure = null;

        Assert.Equal(123.0, proxy.Quote(Address("1"), 10.0));
    }

    // ----- остальные операции не кешируются -----

    [Fact]
    public void отправление_всегда_создаётся_в_настоящей_службе()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        proxy.Ship(Address("1"), 10.0);
        proxy.Ship(Address("1"), 10.0);

        Assert.Equal(2, inner.ShipCalls);
    }

    [Fact]
    public void статус_всегда_запрашивается_у_настоящей_службы()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider();
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        proxy.GetStatus("EX-0001");
        proxy.GetStatus("EX-0001");

        Assert.Equal(2, inner.StatusCalls);
    }

    [Fact]
    public void номер_отправления_приходит_от_настоящей_службы()
    {
        StubDeliveryProvider inner = new StubDeliveryProvider { Tracking = "EX-0042" };
        DeliveryProvider proxy = NewProxy(inner, new ManualTimeSource(Start), 10);

        Assert.Equal("EX-0042", proxy.Ship(Address("1"), 10.0));
    }

    // ----- заместитель вместе с адаптером и имитацией службы -----

    [Fact]
    public void через_адаптер_сто_запросов_по_пяти_парам_дают_пять_обращений_к_чужой_службе()
    {
        ExternalDeliveryService service = new ExternalDeliveryService();
        DeliveryProvider proxy = new CachingDeliveryProvider(
            new ExternalDeliveryAdapter(service), new ManualTimeSource(Start), Lifetime, 100);

        for (int i = 0; i < 100; i++)
            proxy.Quote(Address((i % 5).ToString()), 10.0);

        Assert.Equal(5, service.QuoteCalls);
    }

    [Fact]
    public void без_кеша_через_адаптер_сто_запросов_дают_сто_обращений_к_чужой_службе()
    {
        ExternalDeliveryService service = new ExternalDeliveryService();
        DeliveryProvider direct = new ExternalDeliveryAdapter(service);

        for (int i = 0; i < 100; i++)
            direct.Quote(Address((i % 5).ToString()), 10.0);

        Assert.Equal(100, service.QuoteCalls);
    }

    // ----- защита аргументов -----

    [Fact]
    public void расчёт_стоимости_без_адреса_отклоняется()
    {
        DeliveryProvider proxy = NewProxy(new StubDeliveryProvider(), new ManualTimeSource(Start), 10);

        Assert.Throws<ArgumentNullException>(() => proxy.Quote(null!, 10.0));
    }

    [Fact]
    public void заместитель_без_настоящей_службы_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CachingDeliveryProvider(null!, new ManualTimeSource(Start), Lifetime, 10));
    }

    [Fact]
    public void заместитель_с_нулевым_сроком_годности_не_создаётся()
    {
        Assert.Throws<ArgumentException>(() =>
            new CachingDeliveryProvider(new StubDeliveryProvider(), new ManualTimeSource(Start), TimeSpan.Zero, 10));
    }

    [Fact]
    public void заместитель_с_нулевым_размером_кеша_не_создаётся()
    {
        Assert.Throws<ArgumentException>(() =>
            new CachingDeliveryProvider(new StubDeliveryProvider(), new ManualTimeSource(Start), Lifetime, 0));
    }
}
