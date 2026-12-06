using Xunit;

namespace OrderLab.Tests;

// Задание 1 (ЛР4). Тесты генератора номеров. Многие из них НЕВОЗМОЖНО написать для одиночки:
// у одиночки один экземпляр на всю программу, его нельзя создать заново и нельзя начать с нуля.
public class OrderNumberGeneratorTests
{
    // невозможно для одиночки: его счётчик живёт между тестами, «первый номер» зависит от того, что было раньше
    [Fact]
    public void новый_генератор_выдаёт_первым_номер_один()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator();

        Assert.Equal(1, generator.Next());
    }

    [Fact]
    public void второй_номер_на_единицу_больше_первого()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator();
        generator.Next();

        Assert.Equal(2, generator.Next());
    }

    // невозможно для одиночки: нельзя задать начальное значение
    [Fact]
    public void генератор_продолжает_нумерацию_после_заданного_номера()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator(100);

        Assert.Equal(101, generator.Next());
    }

    // невозможно для одиночки: экземпляр один, независимых счётчиков не бывает
    [Fact]
    public void два_генератора_считают_независимо()
    {
        OrderNumberGenerator firstGenerator = new SequentialOrderNumberGenerator();
        OrderNumberGenerator secondGenerator = new SequentialOrderNumberGenerator();
        firstGenerator.Next();
        firstGenerator.Next();

        Assert.Equal(1, secondGenerator.Next());
    }

    [Fact]
    public void двадцать_номеров_подряд_уникальны()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator();
        HashSet<int> numbers = new HashSet<int>();

        for (int i = 0; i < 20; i++)
            numbers.Add(generator.Next());

        Assert.Equal(20, numbers.Count);
    }

    // допустимая граница: ноль («ничего ещё не выдано»); первое недопустимое: отрицательное
    [Fact]
    public void генератор_с_нулевым_последним_номером_создаётся()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator(0);

        Assert.Equal(1, generator.Next());
    }

    [Fact]
    public void генератор_с_отрицательным_последним_номером_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new SequentialOrderNumberGenerator(-1));
    }

    // номера не повторяются даже при одновременных обращениях из разных потоков
    [Fact]
    public void одновременные_обращения_из_разных_потоков_дают_разные_номера()
    {
        OrderNumberGenerator generator = new SequentialOrderNumberGenerator();
        int[] results = new int[1000];

        Parallel.For(0, results.Length, i => results[i] = generator.Next());

        Assert.Equal(1000, results.Distinct().Count());
    }
}
