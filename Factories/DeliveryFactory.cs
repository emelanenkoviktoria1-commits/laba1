namespace OrderLab;

// Фабрика доставки. Клиентский код просит доставку по названию способа и работает
// с абстрактным типом Delivery, не зная, какой класс создан.
public interface DeliveryFactory
{
    Delivery Create(string method, DeliveryOptions options);
}

public sealed class RegistryDeliveryFactory : DeliveryFactory
{
    private readonly Dictionary<string, Func<DeliveryOptions, Delivery>> registry =
        new Dictionary<string, Func<DeliveryOptions, Delivery>>(StringComparer.OrdinalIgnoreCase);

    public RegistryDeliveryFactory()
    {
        Register("courier", options => new CourierDelivery(options.Cost, options.DistanceKm));
        Register("pickup", options => new PickupDelivery(options.Target));
        Register("post", options => new PostDelivery(options.Cost, options.DistanceKm));
        Register("postamat", options => new PostamatDelivery(options.Cost, options.DistanceKm, options.Target));

    }

    // Зарегистрировать способ доставки: название и способ создания объекта.
    public void Register(string method, Func<DeliveryOptions, Delivery> creator)
    {
        if (string.IsNullOrWhiteSpace(method))
            throw new ArgumentException("Название способа доставки не может быть пустым");
        if (creator is null)
            throw new ArgumentNullException(nameof(creator));
        if (registry.ContainsKey(method))
            throw new ArgumentException($"Способ доставки '{method}' уже зарегистрирован");

        registry[method] = creator;
    }

    public Delivery Create(string method, DeliveryOptions options)
    {
        if (string.IsNullOrWhiteSpace(method))
            throw new ArgumentException("Способ доставки не указан");
        if (options is null)
            throw new ArgumentNullException(nameof(options));

        Func<DeliveryOptions, Delivery>? creator;
        if (!registry.TryGetValue(method, out creator))
        {
            string known = string.Join(", ", registry.Keys);
            throw new ArgumentException(
                $"Неизвестный способ доставки: '{method}'. Доступные способы: {known}");
        }

        return creator(options);
    }
}
