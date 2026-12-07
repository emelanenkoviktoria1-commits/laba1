namespace OrderLab;

// Запрос на оформление заказа: данные, которые клиент передаёт фасаду.
public sealed class CheckoutRequest
{
    private readonly Customer customer;
    private readonly LineSpec[] lines;
    private readonly ShippingAddress address;
    private readonly double weightKg;

    public CheckoutRequest(Customer customer, IReadOnlyList<LineSpec> lines, ShippingAddress address, double weightKg)
    {
        if (customer is null)
            throw new ArgumentNullException(nameof(customer));
        if (lines is null)
            throw new ArgumentNullException(nameof(lines));
        if (address is null)
            throw new ArgumentNullException(nameof(address));
        if (weightKg <= 0)
            throw new ArgumentException("Вес посылки должен быть больше нуля");

        this.customer = customer;
        this.lines = lines.ToArray();
        this.address = address;
        this.weightKg = weightKg;
    }

    public Customer Customer
    {
        get { return customer; }
    }

    public IReadOnlyList<LineSpec> Lines
    {
        get { return Array.AsReadOnly(lines); }
    }

    public ShippingAddress Address
    {
        get { return address; }
    }

    public double WeightKg
    {
        get { return weightKg; }
    }
}
