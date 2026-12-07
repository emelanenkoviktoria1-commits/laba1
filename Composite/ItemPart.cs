namespace OrderLab;

// ЛИСТ: товарная позиция.
public sealed class ItemPart : OrderPart
{
    private readonly string name;
    private readonly int count;
    private readonly double price;

    public ItemPart(string name, int count, double price)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название товара не может быть пустым");
        if (count <= 0)
            throw new ArgumentException("Количество товара должно быть больше нуля");
        if (price <= 0)
            throw new ArgumentException("Цена товара должна быть больше нуля");

        this.name = name;
        this.count = count;
        this.price = price;
    }

    public string Name
    {
        get { return name; }
    }

    public double Total()
    {
        return count * price;
    }

    public int ItemsCount()
    {
        return count;
    }

    public bool Contains(OrderPart part)
    {
        return ReferenceEquals(this, part);
    }

    public string Describe(int depth)
    {
        return new string(' ', depth * 2) + $"- {name}: {count} шт. x {price:F2} = {Total():F2}";
    }
}
