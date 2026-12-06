namespace OrderLab;


public sealed class DeliveryOptions
{
    private readonly double cost;
    private readonly double distanceKm;
    private readonly string target;

    public DeliveryOptions(double cost, double distanceKm, string target)
    {
        this.cost = cost;
        this.distanceKm = distanceKm;
        this.target = target ?? "";
    }

    public double Cost
    {
        get { return cost; }
    }

    public double DistanceKm
    {
        get { return distanceKm; }
    }

    public string Target
    {
        get { return target; }
    }
}
