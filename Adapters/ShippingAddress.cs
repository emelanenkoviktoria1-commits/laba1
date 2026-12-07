namespace OrderLab;

// Адрес доставки в том виде, который принят в ПРОЕКТЕ: город, улица, дом отдельными полями.
// Неизменяемый класс-значение.
public sealed class ShippingAddress
{
    private readonly string city;
    private readonly string street;
    private readonly string house;

    public ShippingAddress(string city, string street, string house)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("Город не может быть пустым");
        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("Улица не может быть пустой");
        if (string.IsNullOrWhiteSpace(house))
            throw new ArgumentException("Дом не может быть пустым");

        this.city = city;
        this.street = street;
        this.house = house;
    }

    public string City
    {
        get { return city; }
    }

    public string Street
    {
        get { return street; }
    }

    public string House
    {
        get { return house; }
    }

    public override string ToString()
    {
        return $"{city}, {street}, {house}";
    }
}
