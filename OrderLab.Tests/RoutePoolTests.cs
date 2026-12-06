using Xunit;

namespace OrderLab.Tests;

// Задание 5 (ЛР4). Пул маршрутных листов.
public class RoutePoolTests
{
    // ----- выдача и возврат -----

    [Fact]
    public void пустой_пул_выдаёт_новый_лист()
    {
        RoutePool pool = new RoutePool(4);

        RouteSheet sheet = pool.Acquire();

        Assert.NotNull(sheet);
    }

    [Fact]
    public void пока_лист_не_возвращён_пул_выдаёт_другой_лист()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet first = pool.Acquire();

        RouteSheet second = pool.Acquire();

        Assert.NotSame(first, second);
    }

    [Fact]
    public void возвращённый_лист_выдаётся_повторно()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet first = pool.Acquire();
        pool.Release(first);

        RouteSheet second = pool.Acquire();

        Assert.Same(first, second);
    }

    [Fact]
    public void после_возврата_лист_числится_свободным()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();

        pool.Release(sheet);

        Assert.Equal(1, pool.FreeCount);
    }

    [Fact]
    public void пока_лист_не_возвращён_он_числится_выданным()
    {
        RoutePool pool = new RoutePool(4);

        pool.Acquire();

        Assert.Equal(1, pool.RentedCount);
    }

    // ----- очистка состояния при возврате (обязательный тест задания) -----

    [Fact]
    public void лист_из_пула_не_хранит_остановки_прошлого_использования()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();
        sheet.Start("Иванов");
        sheet.AddStop(3);
        sheet.AddStop(40);
        pool.Release(sheet);

        RouteSheet reused = pool.Acquire();

        Assert.Equal(0, reused.StopCount);
    }

    [Fact]
    public void лист_из_пула_не_хранит_курьера_прошлого_использования()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();
        sheet.Start("Иванов");
        pool.Release(sheet);

        RouteSheet reused = pool.Acquire();

        Assert.Equal("", reused.Courier);
    }

    [Fact]
    public void лист_из_пула_не_хранит_длину_прошлого_маршрута()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();
        sheet.AddStop(0);
        sheet.AddStop(63);
        pool.Release(sheet);

        RouteSheet reused = pool.Acquire();

        Assert.Equal(0.0, reused.TotalDistanceKm);
    }

    // новый маршрут на переиспользованном листе считается так же, как на новом
    [Fact]
    public void маршрут_на_переиспользованном_листе_считается_без_остатков_прошлого()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();
        sheet.AddStop(0);
        sheet.AddStop(63);
        pool.Release(sheet);

        RouteSheet reused = pool.Acquire();
        reused.AddStop(0);
        reused.AddStop(1);

        Assert.Equal(1.5, reused.TotalDistanceKm);
    }

    // ----- ошибки при возврате -----

    [Fact]
    public void возврат_пустой_ссылки_отклоняется()
    {
        RoutePool pool = new RoutePool(4);

        Assert.Throws<ArgumentNullException>(() => pool.Release(null!));
    }

    [Fact]
    public void возврат_чужого_листа_отклоняется()
    {
        RoutePool pool = new RoutePool(4);

        Assert.Throws<InvalidOperationException>(() => pool.Release(new RouteSheet()));
    }

    [Fact]
    public void повторный_возврат_того_же_листа_отклоняется()
    {
        RoutePool pool = new RoutePool(4);
        RouteSheet sheet = pool.Acquire();
        pool.Release(sheet);

        Assert.Throws<InvalidOperationException>(() => pool.Release(sheet));
    }

    // ----- размер пула -----

    [Fact]
    public void пул_не_хранит_больше_заданного_числа_свободных_листов()
    {
        RoutePool pool = new RoutePool(1);
        RouteSheet first = pool.Acquire();
        RouteSheet second = pool.Acquire();

        pool.Release(first);
        pool.Release(second);

        Assert.Equal(1, pool.FreeCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void пул_нулевого_или_отрицательного_размера_отклоняется(int size)
    {
        Assert.Throws<ArgumentException>(() => new RoutePool(size));
    }

    [Fact]
    public void пул_размером_один_допустим()
    {
        RoutePool pool = new RoutePool(1);

        Assert.Equal(0, pool.FreeCount);
    }

    // ----- пул не меняет результат работы -----

    [Fact]
    public void результат_маршрутов_с_пулом_совпадает_с_результатом_без_пула()
    {
        RoutePool pool = new RoutePool(4);
        double withoutPool;
        double withPool;

        RouteBenchmark.MeasureWithoutPool(50, 10, out withoutPool);
        RouteBenchmark.MeasureWithPool(pool, 50, 10, out withPool);

        Assert.Equal(withoutPool, withPool);
    }

    [Fact]
    public void после_измерения_с_пулом_все_листы_возвращены()
    {
        RoutePool pool = new RoutePool(4);
        double checksum;

        RouteBenchmark.MeasureWithPool(pool, 50, 10, out checksum);

        Assert.Equal(0, pool.RentedCount);
    }
}
