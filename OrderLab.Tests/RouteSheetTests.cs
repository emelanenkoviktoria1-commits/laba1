using Xunit;

namespace OrderLab.Tests;

// Задание 5 (ЛР4). Маршрутный лист: расчёт длины, границы и очистка состояния.
public class RouteSheetTests
{
    [Fact]
    public void новый_лист_пустой()
    {
        RouteSheet sheet = new RouteSheet();

        Assert.Equal(0, sheet.StopCount);
    }

    [Fact]
    public void у_одной_остановки_длина_маршрута_нулевая()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(5);

        Assert.Equal(0.0, sheet.TotalDistanceKm);
    }

    // соседние зоны отстоят на одну клетку сетки, то есть 1,5 км
    [Fact]
    public void расстояние_между_соседними_зонами_по_горизонтали_равно_полутора_километрам()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(0);
        sheet.AddStop(1);

        Assert.Equal(1.5, sheet.TotalDistanceKm);
    }

    [Fact]
    public void расстояние_между_соседними_зонами_по_вертикали_равно_полутора_километрам()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(0);
        sheet.AddStop(8);

        Assert.Equal(1.5, sheet.TotalDistanceKm);
    }

    // по диагонали: корень из двух клеток, умноженный на 1,5
    [Fact]
    public void расстояние_между_зонами_по_диагонали_равно_корню_из_двух_на_полтора()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(0);
        sheet.AddStop(9);

        Assert.Equal(2.1213, sheet.TotalDistanceKm, 4);
    }

    [Fact]
    public void длина_маршрута_складывается_из_участков()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(0);
        sheet.AddStop(1);
        sheet.AddStop(2);

        Assert.Equal(3.0, sheet.TotalDistanceKm);
    }

    [Fact]
    public void курьер_запоминается()
    {
        RouteSheet sheet = new RouteSheet();

        sheet.Start("Иванов");

        Assert.Equal("Иванов", sheet.Courier);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void пустое_имя_курьера_отклоняется(string courier)
    {
        RouteSheet sheet = new RouteSheet();

        Assert.Throws<ArgumentException>(() => sheet.Start(courier));
    }

    // границы номера зоны: 0 и 63 допустимы; -1 и 64 нет
    [Theory]
    [InlineData(0)]
    [InlineData(63)]
    public void крайние_номера_зон_допустимы(int zone)
    {
        RouteSheet sheet = new RouteSheet();

        sheet.AddStop(zone);

        Assert.Equal(1, sheet.StopCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(64)]
    [InlineData(1000)]
    public void номер_зоны_вне_диапазона_отклоняется(int zone)
    {
        RouteSheet sheet = new RouteSheet();

        Assert.Throws<ArgumentException>(() => sheet.AddStop(zone));
    }

    // граница числа остановок: 32 допустимы, 33-я нет
    [Fact]
    public void тридцать_две_остановки_допустимы()
    {
        RouteSheet sheet = new RouteSheet();

        for (int i = 0; i < RouteSheet.MaxStops; i++)
            sheet.AddStop(i);

        Assert.Equal(32, sheet.StopCount);
    }

    [Fact]
    public void тридцать_третья_остановка_отклоняется()
    {
        RouteSheet sheet = new RouteSheet();
        for (int i = 0; i < RouteSheet.MaxStops; i++)
            sheet.AddStop(i);

        Assert.Throws<InvalidOperationException>(() => sheet.AddStop(0));
    }

    // ----- очистка -----

    [Fact]
    public void после_очистки_остановок_нет()
    {
        RouteSheet sheet = new RouteSheet();
        sheet.AddStop(0);
        sheet.AddStop(5);

        sheet.Reset();

        Assert.Equal(0, sheet.StopCount);
    }

    [Fact]
    public void после_очистки_курьера_нет()
    {
        RouteSheet sheet = new RouteSheet();
        sheet.Start("Иванов");

        sheet.Reset();

        Assert.Equal("", sheet.Courier);
    }

    [Fact]
    public void после_очистки_длина_маршрута_нулевая()
    {
        RouteSheet sheet = new RouteSheet();
        sheet.AddStop(0);
        sheet.AddStop(5);

        sheet.Reset();

        Assert.Equal(0.0, sheet.TotalDistanceKm);
    }
}
