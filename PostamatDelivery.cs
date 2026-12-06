namespace OrderLab;


public sealed class PostamatDelivery : Delivery
{
    private readonly string postamatId;

    public PostamatDelivery(double cost, double distanceKm, string postamatId) : base(cost, distanceKm)
    {
        if (string.IsNullOrWhiteSpace(postamatId))
            throw new ArgumentException("Номер постамата не может быть пустым");

        this.postamatId = postamatId;
    }

    public override string GetMethodName()
    {
        return $"Доставка в постамат ({postamatId})";
    }

    // своё правило срока: 1 день на закладку в ячейку плюс 1 день на каждые 400 км
    protected override int CalculateTermDays()
    {
        return 1 + (int)Math.Ceiling(DistanceKm / 400.0);
    }
}
