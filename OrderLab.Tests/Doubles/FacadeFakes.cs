namespace OrderLab.Tests.Doubles;

// Подставные подсистемы для тестов фасада. Каждая записывает своё имя в общий список вызовов,
// поэтому тест проверяет и порядок вызовов, и то, что после отказа остальные подсистемы не вызывались.
// Любую подсистему можно заставить отказать, передав исключение.

public sealed class FakeLineValidator : LineValidator
{
    private readonly List<string> calls;
    private readonly Exception? failure;

    public FakeLineValidator(List<string> calls, Exception? failure = null)
    {
        this.calls = calls;
        this.failure = failure;
    }

    public void Validate(IReadOnlyList<LineSpec> lines)
    {
        calls.Add("validate");
        if (failure is not null)
            throw failure;
    }
}

public sealed class FakePriceCalculator : PriceCalculator
{
    private readonly List<string> calls;
    private readonly double price;
    private readonly Exception? failure;

    public FakePriceCalculator(List<string> calls, double price, Exception? failure = null)
    {
        this.calls = calls;
        this.price = price;
        this.failure = failure;
    }

    public double Calculate(IReadOnlyList<LineSpec> lines, ShippingAddress address, double weightKg)
    {
        calls.Add("price");
        if (failure is not null)
            throw failure;
        return price;
    }
}

public sealed class FakeStockReserver : StockReserver
{
    private readonly List<string> calls;
    private readonly Exception? failure;
    private int releasedCount;

    public FakeStockReserver(List<string> calls, Exception? failure = null)
    {
        this.calls = calls;
        this.failure = failure;
    }

    public int ReleasedCount
    {
        get { return releasedCount; }
    }

    public Reservation Reserve(IReadOnlyList<LineSpec> lines)
    {
        calls.Add("reserve");
        if (failure is not null)
            throw failure;
        return new Reservation(lines);
    }

    public void Release(Reservation reservation)
    {
        calls.Add("release");
        releasedCount++;
    }
}

public sealed class FakeDeliveryProvider : DeliveryProvider
{
    private readonly List<string> calls;
    private readonly string tracking;
    private readonly Exception? failure;

    public FakeDeliveryProvider(List<string> calls, string tracking, Exception? failure = null)
    {
        this.calls = calls;
        this.tracking = tracking;
        this.failure = failure;
    }

    public string Ship(ShippingAddress address, double weightKg)
    {
        calls.Add("ship");
        if (failure is not null)
            throw failure;
        return tracking;
    }

    public ShipmentStatus GetStatus(string trackingId)
    {
        calls.Add("status");
        return ShipmentStatus.Accepted;
    }

    public double Quote(ShippingAddress address, double weightKg)
    {
        calls.Add("quote");
        return 0;
    }
}

public sealed class FakeOrderNotifier : OrderNotifier
{
    private readonly List<string> calls;
    private readonly Exception? failure;

    public FakeOrderNotifier(List<string> calls, Exception? failure = null)
    {
        this.calls = calls;
        this.failure = failure;
    }

    public void Notify(Customer customer, string message)
    {
        calls.Add("notify");
        if (failure is not null)
            throw failure;
    }
}
