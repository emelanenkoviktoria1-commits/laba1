using System.Diagnostics;

namespace OrderLab;

// измерение для задания 5: время построения N маршрутов без пула и с пулом.
// измеряется одна и та же работа; отличается только способ получения маршрутного листа.
public static class RouteBenchmark
{
    // без пула: новый лист на каждый маршрут (каждый раз заново считается таблица расстояний)
    public static TimeSpan MeasureWithoutPool(int routes, int stopsPerRoute, out double checksum)
    {
        double sum = 0;
        Stopwatch watch = Stopwatch.StartNew();

        for (int i = 0; i < routes; i++)
        {
            RouteSheet sheet = new RouteSheet();
            sum += BuildRoute(sheet, i, stopsPerRoute);
        }

        watch.Stop();
        checksum = sum;
        return watch.Elapsed;
    }

    // с пулом: лист берётся из пула и возвращается обратно (при возврате очищается)
    public static TimeSpan MeasureWithPool(RoutePool pool, int routes, int stopsPerRoute, out double checksum)
    {
        double sum = 0;
        Stopwatch watch = Stopwatch.StartNew();

        for (int i = 0; i < routes; i++)
        {
            RouteSheet sheet = pool.Acquire();
            sum += BuildRoute(sheet, i, stopsPerRoute);
            pool.Release(sheet);
        }

        watch.Stop();
        checksum = sum;
        return watch.Elapsed;
    }

    // одинаковая работа в обоих вариантах: курьер, остановки, длина маршрута.
    private static double BuildRoute(RouteSheet sheet, int routeIndex, int stopsPerRoute)
    {
        sheet.Start("Курьер");
        for (int k = 0; k < stopsPerRoute; k++)
            sheet.AddStop((routeIndex * 7 + k * 13) % RouteSheet.Zones);

        return sheet.TotalDistanceKm;
    }
}
