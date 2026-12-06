namespace OrderLab;

///инварианты:
///  сумма заказа строго больше нуля всегда (в момент создания и после скидки)
///  статус меняется только по цепочке new -> paid -> issued, откат назад невозможен
///  отменить можно только заказ в статусе new 
///  номер заказа положителен и задаётся один раз при создании (его выдаёт генератор номеров)
///  общая скидка по правилам не превышает MaxDiscountPercent
///  позиции заказа создаются только внутри заказа и наружу не отдаются
///  заказ без позиций, без заказчика и без адреса, созданный полным конструктором, не существует
/// 
public class Order
{
    //  максимально допустимый процент скидки
    public const double MaxDiscountPercent = 30.0;

    //  максимальная длина комментария
    public const int MaxCommentLength = 200;

    // минимальная сумма, используемая упрощённым конструктором по умолчанию
    private const double DefaultSum = 1.0;

    // все данные заказа закрыты: снаружи их можно только прочитать через геттеры
    private int number;
    private Customer customer;          // АССОЦИАЦИЯ: заказчик живёт независимо от заказа
    private double sum;
    private OrderStatus status;
    private DateTime createdAt;
    private string address;             // адрес доставки этого заказа
    private string? promoCode;          // необязательный промокод
    private string? comment;            // необязательный комментарий

    // КОМПОЗИЦИЯ: позиции создаются внутри заказа и не отдаются наружу
    private List<OrderLine> lines = new List<OrderLine>();

    // АССОЦИАЦИЯ: доставка приходит извне и живёт независимо от заказа
    private Delivery? delivery;

    // АГРЕГАЦИЯ: правила скидок приходят извне, переживут заказ, заказ не знает их типов
    private List<DiscountRule> rules = new List<DiscountRule>();

    // геттеры: только чтение, сеттеров нет вообще
    public int Number
    {
        get { return number; }
    }

    public Customer Customer
    {
        get { return customer; }
    }

    public double Sum
    {
        get { return sum; }
    }

    public OrderStatus Status
    {
        get { return status; }
    }

    public DateTime CreatedAt
    {
        get { return createdAt; }
    }

    public string Address
    {
        get { return address; }
    }

    public string? PromoCode
    {
        get { return promoCode; }
    }

    public string? Comment
    {
        get { return comment; }
    }

    // Delivery неизменяема, поэтому отдать ссылку безопасно
    public Delivery? Delivery
    {
        get { return delivery; }
    }


    // Номер заказа теперь приходит ИЗВНЕ (от генератора номеров), а не берётся из статического счётчика.
    public Order(int number, Customer customer, double sum)
    {
        if (number <= 0)
            throw new ArgumentException("Номер заказа должен быть положительным");
        if (customer is null)
            throw new ArgumentNullException(nameof(customer), "Заказчик должен быть указан");
        if (sum <= 0)
            throw new ArgumentException("Сумма заказа должна быть строго больше нуля");

        this.number = number;
        this.customer = customer;
        this.sum = sum;
        this.status = OrderStatus.New;
        this.createdAt = DateTime.Now;
        this.address = customer.DeliveryAddress;
        this.promoCode = null;
        this.comment = null;
    }


    public Order(int number, Customer customer) : this(number, customer, DefaultSum)
    {
    }

    // Заказ с первой позицией. Позиция создаётся в аргументе, поэтому при ошибке в позиции заказ не создаётся.
    public Order(int number, Customer customer, string item, int count, double price)
        : this(number, customer, new OrderLine(item, count, price))
    {
    }

    private Order(int number, Customer customer, OrderLine firstLine) : this(number, customer, firstLine.GetTotal())
    {
        lines.Add(firstLine);
    }

    // ПОЛНЫЙ конструктор: вызывается строителем (OrderBuilder). Семь параметров, поэтому вызывать его
    // напрямую неудобно: для этого и нужен строитель. Все инварианты проверяются здесь.
    public Order(int number, DateTime createdAt, Customer customer, string address,
                 string? promoCode, string? comment, LineSpec[] lineSpecs)
    {
        if (number <= 0)
            throw new ArgumentException("Номер заказа должен быть положительным");
        if (customer is null)
            throw new ArgumentNullException(nameof(customer), "Заказчик должен быть указан");
        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Адрес заказа не может быть пустым");
        if (lineSpecs is null || lineSpecs.Length == 0)
            throw new ArgumentException("Заказ без позиций не создаётся");
        if (promoCode is not null && !IsValidPromoCode(promoCode))
            throw new ArgumentException("Промокод должен состоять из 3-20 латинских букв и цифр");
        if (comment is not null && comment.Length > MaxCommentLength)
            throw new ArgumentException($"Комментарий не может быть длиннее {MaxCommentLength} символов");

        double total = 0;
        foreach (LineSpec spec in lineSpecs)
        {
            OrderLine line = new OrderLine(spec.Item, spec.Count, spec.Price);
            lines.Add(line);
            total += line.GetTotal();
        }

        this.number = number;
        this.createdAt = createdAt;
        this.customer = customer;
        this.address = address;
        this.promoCode = promoCode;
        this.comment = comment;
        this.status = OrderStatus.New;
        this.sum = total;
    }

    // КОПИРУЮЩИЙ конструктор для прототипа: берёт образец и меняет только номер, дату и адрес.
    private Order(Order sample, int number, DateTime createdAt, string address)
    {
        if (number <= 0)
            throw new ArgumentException("Номер заказа должен быть положительным");
        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Адрес заказа не может быть пустым");

        this.number = number;
        this.createdAt = createdAt;
        this.address = address;

        // эти поля неизменяемые (объекты Customer и Delivery, строки): копию можно делать ПОВЕРХНОСТНО
        this.customer = sample.customer;
        this.delivery = sample.delivery;
        this.promoCode = sample.promoCode;
        this.comment = sample.comment;

        // эти списки изменяемые: копируем сам СПИСОК, иначе копия и образец делили бы его.
        // Элементы (OrderLine, правила скидок) неизменяемы, поэтому сами элементы не клонируем.
        this.lines = new List<OrderLine>(sample.lines);
        this.rules = new List<DiscountRule>(sample.rules);

        // состояние заказа не копируется: копия всегда новая, сумма считается заново по позициям
        this.status = OrderStatus.New;
        double total = 0;
        foreach (OrderLine line in this.lines)
            total += line.GetTotal();
        this.sum = total;
    }

    // Допустимый промокод: от 3 до 20 символов, только латинские буквы и цифры.
    public static bool IsValidPromoCode(string code)
    {
        if (code is null || code.Length < 3 || code.Length > 20)
            return false;

        foreach (char c in code)
        {
            bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
            bool isDigit = c >= '0' && c <= '9';
            if (!isLetter && !isDigit)
                return false;
        }
        return true;
    }

    // ПРОТОТИП: новый заказ копированием этого образца. Меняются только номер, дата и адрес.
    public Order CreateRepeat(int number, DateTime createdAt, string address)
    {
        if (lines.Count == 0)
            throw new InvalidOperationException("Образец без позиций нельзя повторить");

        return new Order(this, number, createdAt, address);
    }

    public void Pay()
    {
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Оплатить можно только новый заказ (текущий статус: {status})");
        status = OrderStatus.Paid;
    }


    public void Issue()
    {
        if (status != OrderStatus.Paid)
            throw new InvalidOperationException(
                $"Выдать можно только оплаченный заказ (текущий статус: {status})");
        status = OrderStatus.Issued;
    }

    public void Cancel()
    {
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Отменить можно только неоплаченный заказ (текущий статус: {status})");
        status = OrderStatus.Cancelled;
    }

    // Добавить позицию. Позицию создаём сами: это и есть композиция.
    public void AddLine(string item, int count, double price)
    {
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Менять состав можно только у нового заказа (текущий статус: {status})");

        OrderLine line = new OrderLine(item, count, price);
        lines.Add(line);
        sum += line.GetTotal();
    }

    // Наружу уходят только строки (копии текста), а не сами позиции и не список.
    public string[] GetLinesInfo()
    {
        string[] result = new string[lines.Count];
        for (int i = 0; i < lines.Count; i++)
            result[i] = lines[i].ToString();
        return result;
    }

    // Общее количество товаров во всех позициях.
    public int GetItemsCount()
    {
        int total = 0;
        foreach (OrderLine line in lines)
            total += line.Count;
        return total;
    }

    // Назначить доставку. Объект приходит извне.
    public void AssignDelivery(Delivery delivery)
    {
        if (delivery is null)
            throw new ArgumentNullException(nameof(delivery), "Доставка должна быть указана");
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Менять доставку можно только у нового заказа (текущий статус: {status})");

        this.delivery = delivery;
    }

    // Добавить правило скидки. Правило приходит извне, его тип заказу неизвестен.
    public void AddDiscountRule(DiscountRule rule)
    {
        if (rule is null)
            throw new ArgumentNullException(nameof(rule), "Правило скидки должно быть указано");
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Менять правила можно только у нового заказа (текущий статус: {status})");

        rules.Add(rule);
    }

    // Применить ВСЕ правила одним циклом, не проверяя их типы.
    // Общая скидка ограничена MaxDiscountPercent: инвариант ЛР1 защищён.
    public void ApplyDiscountRules()
    {
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Скидку можно применить только к новому заказу (текущий статус: {status})");

        int itemsCount = GetItemsCount();
        double totalDiscount = 0;

        foreach (DiscountRule rule in rules)
        {
            double discount = rule.CalculateDiscount(sum, itemsCount);
            if (discount < 0)
                throw new InvalidOperationException("Правило скидки вернуло отрицательное значение");
            totalDiscount += discount;
        }

        double maxDiscount = sum * MaxDiscountPercent / 100.0;
        if (totalDiscount > maxDiscount)
            totalDiscount = maxDiscount;

        double newSum = sum - totalDiscount;
        if (newSum <= 0)
            throw new InvalidOperationException(
                "После применения скидки сумма заказа стала бы некорректной (<= 0)");

        sum = newSum;
    }

    // Итог к оплате: сумма товаров плюс доставка (если она назначена).
    public double CalculateTotal()
    {
        if (delivery is null)
            return sum;
        return sum + delivery.Cost;
    }


    public void ApplyDiscount(double percent)
    {

        ApplyDiscount(percent, sum);
    }


    public void ApplyDiscount(double percent, double maxDiscountSum)
    {
        if (status != OrderStatus.New)
            throw new InvalidOperationException(
                $"Скидку можно применить только к новому заказу (текущий статус: {status})");
        if (percent <= 0)
            throw new ArgumentException("Процент скидки должен быть больше нуля");
        if (percent > MaxDiscountPercent)
            throw new ArgumentException(
                $"Скидка не может превышать {MaxDiscountPercent}% (запрошено {percent}%)");
        if (maxDiscountSum <= 0)
            throw new ArgumentException("Максимальная сумма скидки должна быть больше нуля");

        double discount = sum * percent / 100.0;
        if (discount > maxDiscountSum)
            discount = maxDiscountSum;

        double newSum = sum - discount;
        if (newSum <= 0)
            throw new InvalidOperationException(
                "После применения скидки сумма заказа стала бы некорректной (<= 0)");

        sum = newSum;
    }

    public override string ToString()
    {
        return $"Заказ №{number} ({customer.Name}): {sum:F2} руб., статус: {status}, создан: {createdAt:g}";
    }
}
