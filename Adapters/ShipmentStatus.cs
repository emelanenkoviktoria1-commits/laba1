namespace OrderLab;

// Статус отправления в том виде, который принят в проекте (у чужого API это числовые коды).
public enum ShipmentStatus
{
    Accepted,
    InTransit,
    Delivered,
    Failed
}
