namespace OrderLab;

public sealed class LineSpec
{
    private readonly string item;
    private readonly int count;
    private readonly double price;

    public LineSpec(string item, int count, double price)
    {
        if (string.IsNullOrWhiteSpace(item))
            throw new ArgumentException("Название товара не может быть пустым");
        if (count <= 0)
            throw new ArgumentException("Количество товара должно быть больше нуля");
        if (price <= 0)
            throw new ArgumentException("Цена товара должна быть больше нуля");

        this.item = item;
        this.count = count;
        this.price = price;
    }

    public string Item
    {
        get { return item; }
    }

    public int Count
    {
        get { return count; }
    }

    public double Price
    {
        get { return price; }
    }
}
