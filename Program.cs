namespace OrderLab;

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;


        OrderNumberGenerator numbers = new SequentialOrderNumberGenerator();
        TimeSource time = new SystemTimeSource();
        DeliveryFactory deliveries = new RegistryDeliveryFactory();
        OrderBuilder builder = new OrderBuilder(numbers, time, deliveries);
        RoutePool routePool = new RoutePool(16);

        Customer customer = new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");



        Console.WriteLine("=== Задание 1. Номера заказов выдаёт генератор, переданный через конструктор ===");

        Order first = builder
            .WithCustomer(customer)
            .AddLine("Клавиатура", 2, 1500.0)
            .WithAddress("г. Москва, ул. Ленина, 1")
            .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""))
            .Build();

        Order second = builder
            .WithCustomer(customer)
            .AddLine("Монитор", 1, 20000.0)
            .WithAddress("г. Москва, ул. Ленина, 1")
            .WithDelivery("post", new DeliveryOptions(120.0, 1500.0, ""))
            .Build();

        Console.WriteLine($"Первый заказ получил номер {first.Number}, второй {second.Number}");

        // Задание 2. Фабрика доставки с реестром

        Console.WriteLine();
        Console.WriteLine("=== Задание 2. Фабрика доставки ===");

        string[] methods = { "courier", "pickup", "post" };
        DeliveryOptions options = new DeliveryOptions(250.0, 600.0, "Пункт выдачи, ул. Тверская, 7");

        // клиентский код запрашивает объект у фабрики и работает с абстрактным типом Delivery
        foreach (string method in methods)
        {
            Delivery delivery = deliveries.Create(method, options);
            Console.WriteLine($"{method}: {delivery}");
        }

        Console.WriteLine("Попытка: запросить неизвестный способ доставки");
        try
        {
            deliveries.Create("drone", options);
            Console.WriteLine("  Ошибка: неизвестный способ был создан!");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"  Отбито: {ex.Message}");
        }
       
        // Задание 3. Строитель заказа

        Console.WriteLine();
        Console.WriteLine("=== Задание 3. Строитель ===");

        Order built = builder
            .WithCustomer(customer)
            .AddLine("Клавиатура", 2, 1500.0)
            .AddLine("Мышь", 1, 800.0)
            .WithAddress("г. Казань, ул. Баумана, 5")
            .WithDelivery("pickup", new DeliveryOptions(0.0, 0.0, "Пункт выдачи, ул. Тверская, 7"))
            .WithPromoCode("NEWYEAR")
            .WithComment("Позвонить за час до доставки")
            .Build();
        Console.WriteLine(built);
        Console.WriteLine($"Адрес: {built.Address}, промокод: {built.PromoCode}, комментарий: {built.Comment}");

        Console.WriteLine("Попытка: собрать заказ без позиций");
        try
        {
            builder
                .WithCustomer(customer)
                .WithAddress("г. Москва, ул. Ленина, 1")
                .WithDelivery("courier", new DeliveryOptions(250.0, 600.0, ""))
                .Build();
            Console.WriteLine("  Ошибка: заказ без позиций был создан!");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"  Отбито: {ex.Message}");
        }

        // Задание 4. Прототип: повторный заказ

        Console.WriteLine();
        Console.WriteLine("=== Задание 4. Прототип: повторный заказ ===");

        // образец копируется, меняются только номер, дата и адрес
        Order repeat = built.CreateRepeat(numbers.Next(), time.Now(), "г. Самара, ул. Мира, 10");
        Console.WriteLine($"Образец: {built}, адрес {built.Address}");
        Console.WriteLine($"Копия:   {repeat}, адрес {repeat.Address}");

        repeat.AddLine("Коврик", 1, 300.0);
        Console.WriteLine($"После добавления позиции в копию: сумма копии {repeat.Sum:F2}, сумма образца {built.Sum:F2}");

        // Задание 5. Пул маршрутных листов и измерения

        Console.WriteLine();
        Console.WriteLine("=== Задание 5. Пул объектов: время построения 1000 маршрутов ===");

        const int routes = 1000;
        const int stopsPerRoute = 10;
        const int runs = 5;

        
        double warm;
        RouteBenchmark.MeasureWithoutPool(routes, stopsPerRoute, out warm);
        RouteBenchmark.MeasureWithPool(routePool, routes, stopsPerRoute, out warm);

        double withoutTotalMs = 0;
        double withTotalMs = 0;

        for (int run = 1; run <= runs; run++)
        {
            double checksumWithout;
            double checksumWith;
            TimeSpan timeWithoutPool = RouteBenchmark.MeasureWithoutPool(routes, stopsPerRoute, out checksumWithout);
            TimeSpan timeWithPool = RouteBenchmark.MeasureWithPool(routePool, routes, stopsPerRoute, out checksumWith);

            withoutTotalMs += timeWithoutPool.TotalMilliseconds;
            withTotalMs += timeWithPool.TotalMilliseconds;
            Console.WriteLine($"Запуск {run}: без пула {timeWithoutPool.TotalMilliseconds:F2} мс, с пулом {timeWithPool.TotalMilliseconds:F2} мс");
        }

        double withoutAvg = withoutTotalMs / runs;
        double withAvg = withTotalMs / runs;
        Console.WriteLine($"Среднее: без пула {withoutAvg:F2} мс, с пулом {withAvg:F2} мс, разница {withoutAvg - withAvg:F2} мс");
       
    }
}
