namespace OrderLab;

// Маршрутный лист курьера. Создание ДОРОГОЕ: конструктор вычисляет таблицу расстояний между
// всеми зонами города (64 x 64 = 4096 вычислений). Эта таблица не меняется от маршрута к маршруту,
// поэтому её выгодно создать один раз и переиспользовать. Меняется только состояние маршрута
// (курьер, остановки, длина): оно очищается методом Reset при возврате листа в пул.
public sealed class RouteSheet
{
    public const int GridSize = 8;                  // город разбит на сетку 8 x 8
    public const int Zones = GridSize * GridSize;   // 64 зоны
    public const int MaxStops = 32;                 // не больше 32 остановок в маршруте
    private const double KmPerCell = 1.5;           // расстояние между соседними зонами

    // дорогая часть: создаётся один раз и не меняется
    private readonly double[,] zoneDistances = new double[Zones, Zones];

    // изменяемое состояние маршрута: именно его нужно очищать при возврате в пул
    private readonly int[] stops = new int[MaxStops];
    private int stopCount;
    private string courier = "";
    private double totalDistanceKm;

    public RouteSheet()
    {
        for (int a = 0; a < Zones; a++)
        {
            for (int b = 0; b < Zones; b++)
            {
                double dx = (a % GridSize) - (b % GridSize);
                double dy = (a / GridSize) - (b / GridSize);
                zoneDistances[a, b] = Math.Sqrt(dx * dx + dy * dy) * KmPerCell;
            }
        }
    }

    public string Courier
    {
        get { return courier; }
    }

    public int StopCount
    {
        get { return stopCount; }
    }

    public double TotalDistanceKm
    {
        get { return totalDistanceKm; }
    }

    public void Start(string courier)
    {
        if (string.IsNullOrWhiteSpace(courier))
            throw new ArgumentException("Имя курьера не может быть пустым");

        this.courier = courier;
    }

    public void AddStop(int zone)
    {
        if (zone < 0 || zone >= Zones)
            throw new ArgumentException("Номер зоны вне диапазона");
        if (stopCount >= MaxStops)
            throw new InvalidOperationException("В маршрутном листе больше нет места для остановок");

        if (stopCount > 0)
            totalDistanceKm += zoneDistances[stops[stopCount - 1], zone];

        stops[stopCount] = zone;
        stopCount++;
    }

    // Очистка состояния: после неё лист не хранит ничего от предыдущего маршрута.
    public void Reset()
    {
        Array.Clear(stops, 0, stops.Length);
        stopCount = 0;
        courier = "";
        totalDistanceKm = 0;
    }
}
