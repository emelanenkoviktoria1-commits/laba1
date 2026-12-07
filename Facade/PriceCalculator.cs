namespace OrderLab;

// Подсистема «расчёт стоимости».
public interface PriceCalculator
{
    // Итоговая стоимость: товары плюс доставка, в рублях.
    double Calculate(IReadOnlyList<LineSpec> lines, ShippingAddress address, double weightKg);
}

// Стоимость товаров считается по ценам позиций, стоимость доставки спрашивается у службы доставки.
public sealed class DeliveryPriceCalculator : PriceCalculator
{
    private readonly DeliveryProvider delivery;

    public DeliveryPriceCalculator(DeliveryProvider delivery)
    {
        if (delivery is null)
            throw new ArgumentNullException(nameof(delivery));

        this.delivery = delivery;
    }

    public double Calculate(IReadOnlyList<LineSpec> lines, ShippingAddress address, double weightKg)
    {
        double total = 0;
        foreach (LineSpec line in lines)
            total += line.Count * line.Price;

        return total + delivery.Quote(address, weightKg);
    }
}
