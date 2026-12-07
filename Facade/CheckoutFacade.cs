namespace OrderLab;

// ФАСАД: единая простая точка входа для сценария «оформление заказа».
// Объединяет пять подсистем: проверка позиций, расчёт стоимости, резервирование товара,
// создание доставки и уведомление. Фасад содержит ТОЛЬКО вызовы и передачу данных; правила
// (лимиты, цены, остатки, тарифы) остались в подсистемах.
// Подсистемы остаются доступны напрямую: клиент может обратиться к ним, минуя фасад.
public sealed class CheckoutFacade
{
    private readonly LineValidator validator;
    private readonly PriceCalculator pricing;
    private readonly StockReserver stock;
    private readonly DeliveryProvider delivery;
    private readonly OrderNotifier notifier;

    public CheckoutFacade(LineValidator validator, PriceCalculator pricing, StockReserver stock,
                          DeliveryProvider delivery, OrderNotifier notifier)
    {
        if (validator is null)
            throw new ArgumentNullException(nameof(validator));
        if (pricing is null)
            throw new ArgumentNullException(nameof(pricing));
        if (stock is null)
            throw new ArgumentNullException(nameof(stock));
        if (delivery is null)
            throw new ArgumentNullException(nameof(delivery));
        if (notifier is null)
            throw new ArgumentNullException(nameof(notifier));

        this.validator = validator;
        this.pricing = pricing;
        this.stock = stock;
        this.delivery = delivery;
        this.notifier = notifier;
    }

    public CheckoutResult PlaceOrder(CheckoutRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        // 1. проверка позиций, 2. расчёт стоимости: при отказе ещё ничего не изменено
        validator.Validate(request.Lines);
        double total = pricing.Calculate(request.Lines, request.Address, request.WeightKg);

        // 3. резервирование товара
        Reservation reservation = stock.Reserve(request.Lines);

        // 4. создание доставки; при отказе резерв снимается, данные не остаются в промежуточном состоянии
        string trackingId;
        try
        {
            trackingId = delivery.Ship(request.Address, request.WeightKg);
        }
        catch
        {
            stock.Release(reservation);
            throw;
        }

        // 5. уведомление: заказ уже оформлен, поэтому сбой уведомления не отменяет его, а отражается в результате
        bool notificationSent = true;
        try
        {
            notifier.Notify(request.Customer, $"Заказ оформлен, номер отправления {trackingId}");
        }
        catch (NotificationException)
        {
            notificationSent = false;
        }

        return new CheckoutResult(total, trackingId, notificationSent);
    }
}
