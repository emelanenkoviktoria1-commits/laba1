using OrderLab.Tests.Doubles;
using Xunit;

namespace OrderLab.Tests;

// Кеш со сроком годности и ограничением размера (общая основа кеша репозитория и кеша стоимости доставки).
public class ExpiringCacheTests
{
    private static readonly DateTime Start = new DateTime(2026, 5, 1, 12, 0, 0);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private static ExpiringCache<string, int> NewCache(ManualTimeSource time, int maxEntries)
    {
        return new ExpiringCache<string, int>(time, Lifetime, maxEntries);
    }

    // ----- хранение -----

    [Fact]
    public void сохранённое_значение_находится()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);
        cache.Put("a", 1);

        int value;
        cache.TryGet("a", out value);

        Assert.Equal(1, value);
    }

    [Fact]
    public void сохранённое_значение_сообщает_о_нахождении()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);
        cache.Put("a", 1);

        int value;

        Assert.True(cache.TryGet("a", out value));
    }

    [Fact]
    public void несохранённое_значение_не_находится()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);

        int value;

        Assert.False(cache.TryGet("a", out value));
    }

    [Fact]
    public void повторная_запись_заменяет_значение()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);
        cache.Put("a", 1);
        cache.Put("a", 2);

        int value;
        cache.TryGet("a", out value);

        Assert.Equal(2, value);
    }

    // ----- срок годности: граница между «ещё годна» и «уже устарела» -----

    [Fact]
    public void запись_годна_за_тик_до_конца_срока()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 10);
        cache.Put("a", 1);
        time.Advance(Lifetime - TimeSpan.FromTicks(1));

        int value;

        Assert.True(cache.TryGet("a", out value));
    }

    [Fact]
    public void запись_устаревает_ровно_по_истечении_срока()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 10);
        cache.Put("a", 1);
        time.Advance(Lifetime);

        int value;

        Assert.False(cache.TryGet("a", out value));
    }

    [Fact]
    public void запись_устаревает_после_истечения_срока()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 10);
        cache.Put("a", 1);
        time.Advance(Lifetime + TimeSpan.FromHours(1));

        int value;

        Assert.False(cache.TryGet("a", out value));
    }

    [Fact]
    public void повторная_запись_продлевает_срок_годности()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 10);
        cache.Put("a", 1);
        time.Advance(TimeSpan.FromMinutes(9));
        cache.Put("a", 1);
        time.Advance(TimeSpan.FromMinutes(9));

        int value;

        Assert.True(cache.TryGet("a", out value));
    }

    // ----- правила сброса -----

    [Fact]
    public void удалённая_запись_не_находится()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);
        cache.Put("a", 1);

        cache.Remove("a");

        int value;
        Assert.False(cache.TryGet("a", out value));
    }

    [Fact]
    public void удаление_отсутствующей_записи_допустимо()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);

        Exception? error = Record.Exception(() => cache.Remove("нет такой"));

        Assert.Null(error);
    }

    [Fact]
    public void после_очистки_записей_нет()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 10);
        cache.Put("a", 1);
        cache.Put("b", 2);

        cache.Clear();

        Assert.Equal(0, cache.Count);
    }

    // ----- ограничение размера -----

    [Fact]
    public void при_переполнении_вытесняется_самая_старая_запись()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 2);
        cache.Put("a", 1);
        time.Advance(TimeSpan.FromMinutes(1));
        cache.Put("b", 2);
        time.Advance(TimeSpan.FromMinutes(1));

        cache.Put("c", 3);

        int value;
        Assert.False(cache.TryGet("a", out value));
    }

    [Fact]
    public void при_переполнении_более_новые_записи_остаются()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 2);
        cache.Put("a", 1);
        time.Advance(TimeSpan.FromMinutes(1));
        cache.Put("b", 2);
        time.Advance(TimeSpan.FromMinutes(1));

        cache.Put("c", 3);

        int value;
        Assert.True(cache.TryGet("b", out value));
    }

    [Fact]
    public void размер_кеша_не_превышает_заданный()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 2);

        cache.Put("a", 1);
        cache.Put("b", 2);
        cache.Put("c", 3);

        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void при_переполнении_сначала_удаляются_просроченные_записи()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 2);
        cache.Put("a", 1);
        time.Advance(TimeSpan.FromMinutes(5));
        cache.Put("b", 2);
        time.Advance(TimeSpan.FromMinutes(6));   // «a» уже устарела (11 минут), «b» ещё годна (6 минут)

        cache.Put("c", 3);

        int value;
        Assert.True(cache.TryGet("b", out value));   // живая запись не вытеснена, ушла просроченная
    }

    [Fact]
    public void замена_существующей_записи_не_вытесняет_других()
    {
        ManualTimeSource time = new ManualTimeSource(Start);
        ExpiringCache<string, int> cache = NewCache(time, 2);
        cache.Put("a", 1);
        cache.Put("b", 2);

        cache.Put("a", 10);

        int value;
        Assert.True(cache.TryGet("b", out value));
    }

    [Fact]
    public void кеш_на_одну_запись_допустим()
    {
        ExpiringCache<string, int> cache = NewCache(new ManualTimeSource(Start), 1);
        cache.Put("a", 1);

        int value;

        Assert.True(cache.TryGet("a", out value));
    }

    // ----- защита конструктора -----

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void кеш_нулевого_или_отрицательного_размера_отклоняется(int maxEntries)
    {
        Assert.Throws<ArgumentException>(() => NewCache(new ManualTimeSource(Start), maxEntries));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void кеш_с_нулевым_или_отрицательным_сроком_годности_отклоняется(int minutes)
    {
        Assert.Throws<ArgumentException>(() =>
            new ExpiringCache<string, int>(new ManualTimeSource(Start), TimeSpan.FromMinutes(minutes), 10));
    }

    [Fact]
    public void кеш_без_источника_времени_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new ExpiringCache<string, int>(null!, Lifetime, 10));
    }
}
