namespace OrderLab;

// Пул маршрутных листов. Хранит свободные листы, выдаёт их по запросу и принимает обратно.
// При возврате лист ОЧИЩАЕТСЯ, иначе следующий получатель увидел бы чужой маршрут.
// Пул не потокобезопасен: рассчитан на использование из одного потока.
public sealed class RoutePool
{
    private readonly Stack<RouteSheet> free = new Stack<RouteSheet>();
    private readonly HashSet<RouteSheet> rented = new HashSet<RouteSheet>();
    private readonly int maxFree;

    // maxFree: сколько свободных листов пул держит у себя; лишние при возврате просто отбрасываются
    public RoutePool(int maxFree)
    {
        if (maxFree <= 0)
            throw new ArgumentException("Размер пула должен быть положительным");

        this.maxFree = maxFree;
    }

    public int FreeCount
    {
        get { return free.Count; }
    }

    public int RentedCount
    {
        get { return rented.Count; }
    }

    // Получить лист: свободный из пула либо новый, если свободных нет.
    public RouteSheet Acquire()
    {
        RouteSheet sheet;
        if (free.Count > 0)
            sheet = free.Pop();
        else
            sheet = new RouteSheet();

        rented.Add(sheet);
        return sheet;
    }

    // Вернуть лист в пул. Вернуть можно только выданный пулом лист и только один раз.
    public void Release(RouteSheet sheet)
    {
        if (sheet is null)
            throw new ArgumentNullException(nameof(sheet));
        if (!rented.Remove(sheet))
            throw new InvalidOperationException("Этот лист не выдавался пулом или уже возвращён");

        sheet.Reset();   // очистка состояния при возврате

        if (free.Count < maxFree)
            free.Push(sheet);
    }
}
