using Xunit;

namespace OrderLab.Tests;

// Инвариант: номер заказа положителен и задаётся один раз при создании.
// Номер теперь выдаёт генератор (см. OrderNumberGeneratorTests), а заказ получает его параметром.
public class OrderNumberTests
{
    private static Customer NewCustomer()
    {
        return new Customer("Иванов Пётр", "+7-900-111-22-33", "г. Москва, ул. Ленина, 1");
    }

    [Fact]
    public void номер_заказа_берётся_из_параметра()
    {
        Order order = new Order(7, NewCustomer(), 100.0);

        Assert.Equal(7, order.Number);
    }

    // допустимая граница: наименьший положительный номер
    [Fact]
    public void заказ_с_номером_один_создаётся()
    {
        Order order = new Order(1, NewCustomer(), 100.0);

        Assert.Equal(1, order.Number);
    }

    // первое недопустимое значение: ноль, дальше отрицательные
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void заказ_с_нулевым_или_отрицательным_номером_отклоняется(int number)
    {
        Assert.Throws<ArgumentException>(() => new Order(number, NewCustomer(), 100.0));
    }

    [Fact]
    public void заказ_с_первой_позицией_и_нулевым_номером_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new Order(0, NewCustomer(), "Ноутбук", 1, 100.0));
    }
}
