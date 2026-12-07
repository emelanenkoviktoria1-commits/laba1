namespace OrderLab;

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // ================================================================
        // ТОЧКА СБОРКИ: здесь создаются конкретные классы и задаётся ПОРЯДОК НАЛОЖЕНИЯ декораторов.
        // Сами декораторы друг о друге не знают: каждый знает только интерфейс.
        // ================================================================

        TimeSource time = new SystemTimeSource();
        OperationLog log = new ConsoleOperationLog();
        OrderNumberGenerator numbers = new SequentialOrderNumberGenerator();
        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
        ShippingAddress address = new ShippingAddress("Москва", "Ленина", "1");

        // задание 1: чужая служба доставки за адаптером
        ExternalDeliveryService externalService = new ExternalDeliveryService();
        DeliveryProvider provider = new ExternalDeliveryAdapter(externalService);

        // задание 2: цепочка декораторов (журнал снаружи, кеш в середине, повтор внутри)
        OrderQueue queue = new OrderQueue();
        OrderRepository storage = new QueueOrderRepository(queue);
        OrderRepository repository = new LoggingOrderRepository(
            new CachingOrderRepository(new RetryingOrderRepository(storage, 3), time, TimeSpan.FromMinutes(5), 100),
            log);

        // задание 2 (для сравнения): те же декораторы в другом порядке: кеш снаружи, журнал внутри
        OrderRepository reversed = new CachingOrderRepository(
            new LoggingOrderRepository(storage, log), time, TimeSpan.FromMinutes(5), 100);

        // задание 5 (измерение): чужая служба без кеша и с кешем, у каждой свой счётчик обращений
        ExternalDeliveryService plainService = new ExternalDeliveryService();
        DeliveryProvider direct = new ExternalDeliveryAdapter(plainService);
        ExternalDeliveryService countedService = new ExternalDeliveryService();
        DeliveryProvider withCache = new CachingDeliveryProvider(
            new ExternalDeliveryAdapter(countedService), time, TimeSpan.FromMinutes(10), 100);

        // задание 5: источник для ленивой истории заказов (берёт заказы из репозитория с декораторами)
        OrderHistoryLoader loader = new RepositoryOrderHistoryLoader(repository);

        // задание 5: заместитель с кешем стоимости доставки (используется в фасаде)
        DeliveryProvider cachedProvider = new CachingDeliveryProvider(provider, time, TimeSpan.FromMinutes(10), 100);

        // задание 4: подсистемы и фасад
        InMemoryStock stock = new InMemoryStock();
        stock.Add("Клавиатура", 5);
        stock.Add("Мышь", 2);
        CheckoutFacade facade = new CheckoutFacade(
            new SimpleLineValidator(),
            new DeliveryPriceCalculator(cachedProvider),
            stock,
            cachedProvider,
            new ConsoleOrderNotifier());

        // ================================================================
        // Задание 1. Адаптер
        // ================================================================

        Console.WriteLine("=== Задание 1. Адаптер к чужому API службы доставки ===");

        Console.WriteLine($"Стоимость доставки 10 кг: {provider.Quote(address, 10.0):F2} руб.");
        string trackingId = provider.Ship(address, 10.0);
        Console.WriteLine($"Отправление {trackingId}, статус: {provider.GetStatus(trackingId)}");

        Console.WriteLine("Попытка: отправить посылку весом 100 кг (чужая служба принимает не больше 150 фунтов)");
        try
        {
            provider.Ship(address, 100.0);
            Console.WriteLine("  Ошибка: слишком тяжёлая посылка была принята!");
        }
        catch (DeliveryException ex)
        {
            Console.WriteLine($"  Код ответа превращён в исключение: {ex.Message}");
        }

        // ================================================================
        // Задание 2. Декораторы репозитория
        // ================================================================

        Console.WriteLine();
        Console.WriteLine("=== Задание 2. Цепочка декораторов: журнал, кеш, повтор ===");

        Order saved = new Order(numbers.Next(), customer, 1000.0);
        repository.Save(saved);
        repository.FindByNumber(saved.Number);
        repository.FindByNumber(saved.Number);   // второе чтение берётся из кеша, но журнал снаружи его фиксирует

        Console.WriteLine("Тот же набор декораторов в другом порядке (кеш снаружи, журнал внутри):");
        reversed.FindByNumber(saved.Number);
        reversed.FindByNumber(saved.Number);     // из кеша: журнал внутри эту операцию уже не видит

        // ================================================================
        // Задание 3. Компоновщик
        // ================================================================

        Console.WriteLine();
        Console.WriteLine("=== Задание 3. Составной заказ ===");

        SetPart orderTree = new SetPart("Заказ");
        orderTree.Add(new ItemPart("Ноутбук", 1, 60000.0));

        SetPart gamingSet = new SetPart("Игровой набор");
        gamingSet.Add(new ItemPart("Мышь", 1, 2000.0));

        SetPart accessories = new SetPart("Аксессуары");
        accessories.Add(new ItemPart("Коврик", 2, 500.0));
        accessories.Add(new ItemPart("Наушники", 1, 3000.0));

        gamingSet.Add(accessories);
        orderTree.Add(gamingSet);

        Console.WriteLine(orderTree.Describe(0));
        Console.WriteLine($"Итого: {orderTree.Total():F2} руб., товаров: {orderTree.ItemsCount()}");

        Console.WriteLine("Попытка: добавить корневой набор внутрь вложенного (получился бы цикл)");
        try
        {
            accessories.Add(orderTree);
            Console.WriteLine("  Ошибка: цикл был создан!");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"  Отбито: {ex.Message}");
        }

        // ================================================================
        // Задание 4. Фасад
        // ================================================================

        Console.WriteLine();
        Console.WriteLine("=== Задание 4. Фасад оформления заказа ===");

        CheckoutRequest okRequest = new CheckoutRequest(
            customer, new LineSpec[] { new LineSpec("Клавиатура", 2, 1500.0) }, address, 3.0);
        CheckoutResult result = facade.PlaceOrder(okRequest);
        Console.WriteLine($"Заказ оформлен: итого {result.Total:F2} руб., отправление {result.TrackingId}");
        Console.WriteLine($"Остаток «Клавиатура» на складе: {stock.GetAvailable("Клавиатура")}");

        Console.WriteLine("Попытка: заказать 10 клавиатур при остатке 3");
        CheckoutRequest tooMany = new CheckoutRequest(
            customer, new LineSpec[] { new LineSpec("Клавиатура", 10, 1500.0) }, address, 3.0);
        try
        {
            facade.PlaceOrder(tooMany);
            Console.WriteLine("  Ошибка: заказ был оформлен!");
        }
        catch (OutOfStockException ex)
        {
            Console.WriteLine($"  Отказ подсистемы склада: {ex.Message}");
            Console.WriteLine($"  Остаток «Клавиатура» не изменился: {stock.GetAvailable("Клавиатура")}");
        }

        // сценарий в обход фасада: клиент обращается к подсистемам напрямую
        Console.WriteLine($"Напрямую, минуя фасад: остаток «Мышь» {stock.GetAvailable("Мышь")}, " +
                          $"стоимость доставки 5 кг {cachedProvider.Quote(address, 5.0):F2} руб.");

        // ================================================================
        // Задание 5. Заместитель
        // ================================================================

        Console.WriteLine();
        Console.WriteLine("=== Задание 5. Заместитель: кеш стоимости доставки и ленивая история ===");

        // измерение: 100 запросов стоимости по 5 разным парам «адрес - вес»
        ShippingAddress[] addresses = new ShippingAddress[5];
        for (int k = 0; k < addresses.Length; k++)
            addresses[k] = new ShippingAddress("Москва", "Ленина", (k + 1).ToString());

        for (int i = 0; i < 100; i++)
            direct.Quote(addresses[i % 5], 10.0);

        for (int i = 0; i < 100; i++)
            withCache.Quote(addresses[i % 5], 10.0);

        Console.WriteLine("100 запросов стоимости по 5 разным парам «адрес - вес»:");
        Console.WriteLine($"  без кеша обращений к чужой службе: {plainService.QuoteCalls}");
        Console.WriteLine($"  с кешем обращений к чужой службе:  {countedService.QuoteCalls}");

        // ленивая загрузка: строка «GetAll» в журнале появится только при первом обращении к истории
        OrderHistory history = new LazyOrderHistory(customer, loader);
        Console.WriteLine("История заказов клиента создана, но ещё не загружена (в журнале нет GetAll).");
        Console.WriteLine($"Первое обращение, заказов в истории: {history.GetOrders().Count}");
        Console.WriteLine($"Второе обращение, заказов в истории: {history.GetOrders().Count} (загрузки нет)");
    }
}
