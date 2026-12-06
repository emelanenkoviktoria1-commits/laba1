namespace OrderLab;
public sealed class OrderBuilder
{
    private readonly OrderNumberGenerator numbers;
    private readonly TimeSource time;
    private readonly DeliveryFactory deliveries;

    private Customer? customer;
    private readonly List<LineSpec> lines = new List<LineSpec>();
    private string? address;
    private string? deliveryMethod;
    private DeliveryOptions? deliveryOptions;
    private string? promoCode;
    private string? comment;

    public OrderBuilder(OrderNumberGenerator numbers, TimeSource time, DeliveryFactory deliveries)
    {
        if (numbers is null)
            throw new ArgumentNullException(nameof(numbers));
        if (time is null)
            throw new ArgumentNullException(nameof(time));
        if (deliveries is null)
            throw new ArgumentNullException(nameof(deliveries));

        this.numbers = numbers;
        this.time = time;
        this.deliveries = deliveries;
    }

    public OrderBuilder WithCustomer(Customer customer)
    {
        this.customer = customer;
        return this;
    }

    // позиция проверяется сразу: LineSpec не создаётся с неверными данными
    public OrderBuilder AddLine(string item, int count, double price)
    {
        lines.Add(new LineSpec(item, count, price));
        return this;
    }

    public OrderBuilder WithAddress(string address)
    {
        this.address = address;
        return this;
    }

    public OrderBuilder WithDelivery(string method, DeliveryOptions options)
    {
        this.deliveryMethod = method;
        this.deliveryOptions = options;
        return this;
    }

    public OrderBuilder WithPromoCode(string promoCode)
    {
        this.promoCode = promoCode;
        return this;
    }

    public OrderBuilder WithComment(string comment)
    {
        this.comment = comment;
        return this;
    }

    public Order Build()
    {
        Customer? buildCustomer = customer;
        string? buildAddress = address;
        string? buildMethod = deliveryMethod;
        DeliveryOptions? buildOptions = deliveryOptions;

        if (buildCustomer is null)
            throw new InvalidOperationException("Не указан заказчик");
        if (lines.Count == 0)
            throw new InvalidOperationException("В заказе нет позиций: заказ без позиций не создаётся");
        if (string.IsNullOrWhiteSpace(buildAddress))
            throw new InvalidOperationException("Не указан адрес заказа");
        if (buildMethod is null || buildOptions is null)
            throw new InvalidOperationException("Не указан способ доставки");

        if (promoCode is not null && !Order.IsValidPromoCode(promoCode))
            throw new ArgumentException("Промокод должен состоять из 3-20 латинских букв и цифр");
        if (comment is not null && comment.Length > Order.MaxCommentLength)
            throw new ArgumentException($"Комментарий не может быть длиннее {Order.MaxCommentLength} символов");

        // доставка создаётся до выдачи номера: неизвестный способ отклонится, не расходуя номер
        Delivery delivery = deliveries.Create(buildMethod, buildOptions);

        int number = numbers.Next();
        DateTime createdAt = time.Now();

        // ToArray делает копию: изменение строителя после сборки не затронет готовый заказ
        Order order = new Order(number, createdAt, buildCustomer, buildAddress, promoCode, comment, lines.ToArray());
        order.AssignDelivery(delivery);

        Reset();   // после успешной сборки строитель готов к новому заказу и не помнит прежний
        return order;
    }

    // при неудачной сборке состояние сохраняется: можно дозаполнить недостающее и повторить Build.
    private void Reset()
    {
        customer = null;
        lines.Clear();
        address = null;
        deliveryMethod = null;
        deliveryOptions = null;
        promoCode = null;
        comment = null;
    }
}
