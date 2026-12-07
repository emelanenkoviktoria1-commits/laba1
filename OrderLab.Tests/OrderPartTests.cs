using Xunit;

namespace OrderLab.Tests;

// Задание 3 (ЛР5). Компоновщик: составной заказ из позиций и вложенных наборов.
public class OrderPartTests
{
    // дерево на четыре уровня:
    //   Заказ                              (корень)
    //     - Ноутбук 1 x 60000
    //     [Игровой набор]
    //       - Мышь 1 x 2000
    //       [Аксессуары]
    //         - Коврик 2 x 500
    //         - Наушники 1 x 3000
    private static SetPart NewTree()
    {
        SetPart root = new SetPart("Заказ");
        root.Add(new ItemPart("Ноутбук", 1, 60000.0));

        SetPart gaming = new SetPart("Игровой набор");
        gaming.Add(new ItemPart("Мышь", 1, 2000.0));

        SetPart accessories = new SetPart("Аксессуары");
        accessories.Add(new ItemPart("Коврик", 2, 500.0));
        accessories.Add(new ItemPart("Наушники", 1, 3000.0));

        gaming.Add(accessories);
        root.Add(gaming);
        return root;
    }

    // ----- лист -----

    [Fact]
    public void стоимость_позиции_равна_цене_на_количество()
    {
        OrderPart item = new ItemPart("Клавиатура", 2, 1500.0);

        Assert.Equal(3000.0, item.Total());
    }

    [Fact]
    public void количество_товаров_в_позиции_равно_её_количеству()
    {
        OrderPart item = new ItemPart("Клавиатура", 2, 1500.0);

        Assert.Equal(2, item.ItemsCount());
    }

    [Fact]
    public void название_позиции_доступно()
    {
        OrderPart item = new ItemPart("Клавиатура", 2, 1500.0);

        Assert.Equal("Клавиатура", item.Name);
    }

    // допустимая граница: одна штука; первое недопустимое: ноль
    [Fact]
    public void позиция_в_одну_штуку_допустима()
    {
        OrderPart item = new ItemPart("Клавиатура", 1, 1500.0);

        Assert.Equal(1, item.ItemsCount());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void позиция_с_нулевым_или_отрицательным_количеством_отклоняется(int count)
    {
        Assert.Throws<ArgumentException>(() => new ItemPart("Клавиатура", count, 1500.0));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void позиция_с_нулевой_или_отрицательной_ценой_отклоняется(double price)
    {
        Assert.Throws<ArgumentException>(() => new ItemPart("Клавиатура", 1, price));
    }

    [Fact]
    public void позиция_с_пустым_названием_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new ItemPart("   ", 1, 1500.0));
    }

    // ----- узел -----

    [Fact]
    public void пустой_набор_стоит_ноль()
    {
        OrderPart set = new SetPart("Набор");

        Assert.Equal(0.0, set.Total());
    }

    [Fact]
    public void пустой_набор_не_содержит_товаров()
    {
        OrderPart set = new SetPart("Набор");

        Assert.Equal(0, set.ItemsCount());
    }

    [Fact]
    public void стоимость_набора_равна_сумме_стоимостей_потомков()
    {
        SetPart set = new SetPart("Набор");
        set.Add(new ItemPart("Мышь", 1, 2000.0));
        set.Add(new ItemPart("Коврик", 2, 500.0));

        Assert.Equal(3000.0, set.Total());
    }

    [Fact]
    public void набор_с_пустым_названием_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new SetPart("  "));
    }

    [Fact]
    public void число_непосредственных_потомков_не_учитывает_вложенные()
    {
        SetPart root = NewTree();

        Assert.Equal(2, root.ChildCount);   // ноутбук и игровой набор
    }

    // ----- обход вложенного дерева -----

    [Fact]
    public void стоимость_дерева_из_четырёх_уровней_считается_обходом_всех_потомков()
    {
        SetPart root = NewTree();

        Assert.Equal(66000.0, root.Total());   // 60000 + (2000 + (1000 + 3000))
    }

    [Fact]
    public void стоимость_вложенного_набора_считается_по_его_потомкам()
    {
        SetPart accessories = new SetPart("Аксессуары");
        accessories.Add(new ItemPart("Коврик", 2, 500.0));
        accessories.Add(new ItemPart("Наушники", 1, 3000.0));

        Assert.Equal(4000.0, accessories.Total());
    }

    [Fact]
    public void количество_товаров_дерева_считается_обходом_всех_потомков()
    {
        SetPart root = NewTree();

        Assert.Equal(5, root.ItemsCount());   // 1 + 1 + 2 + 1
    }

    [Fact]
    public void добавление_в_набор_после_создания_меняет_стоимость_родителей()
    {
        SetPart root = new SetPart("Заказ");
        SetPart inner = new SetPart("Набор");
        root.Add(inner);

        inner.Add(new ItemPart("Мышь", 1, 2000.0));

        Assert.Equal(2000.0, root.Total());
    }

    // ----- удаление -----

    [Fact]
    public void удаление_потомка_уменьшает_стоимость()
    {
        SetPart set = new SetPart("Набор");
        ItemPart mouse = new ItemPart("Мышь", 1, 2000.0);
        set.Add(mouse);
        set.Add(new ItemPart("Коврик", 2, 500.0));

        set.Remove(mouse);

        Assert.Equal(1000.0, set.Total());
    }

    [Fact]
    public void удаление_существующего_потомка_сообщает_об_успехе()
    {
        SetPart set = new SetPart("Набор");
        ItemPart mouse = new ItemPart("Мышь", 1, 2000.0);
        set.Add(mouse);

        Assert.True(set.Remove(mouse));
    }

    [Fact]
    public void удаление_отсутствующего_потомка_сообщает_об_отказе()
    {
        SetPart set = new SetPart("Набор");

        Assert.False(set.Remove(new ItemPart("Мышь", 1, 2000.0)));
    }

    [Fact]
    public void удаление_вложенного_набора_убирает_его_стоимость_у_родителя()
    {
        SetPart root = new SetPart("Заказ");
        root.Add(new ItemPart("Ноутбук", 1, 60000.0));
        SetPart inner = new SetPart("Набор");
        inner.Add(new ItemPart("Мышь", 1, 2000.0));
        root.Add(inner);

        root.Remove(inner);

        Assert.Equal(60000.0, root.Total());
    }

    // ----- защита от циклов и повторов -----

    [Fact]
    public void набор_нельзя_добавить_в_самого_себя()
    {
        SetPart set = new SetPart("Набор");

        Assert.Throws<ArgumentException>(() => set.Add(set));
    }

    [Fact]
    public void предка_нельзя_добавить_в_его_потомка()
    {
        SetPart root = new SetPart("Заказ");
        SetPart child = new SetPart("Набор");
        root.Add(child);

        Assert.Throws<ArgumentException>(() => child.Add(root));
    }

    [Fact]
    public void предка_нельзя_добавить_в_потомка_на_любой_глубине()
    {
        SetPart root = NewTree();
        SetPart deep = new SetPart("глубокий");
        root.Add(deep);

        Assert.Throws<ArgumentException>(() => deep.Add(root));
    }

    [Fact]
    public void сообщение_о_цикле_называет_причину()
    {
        SetPart set = new SetPart("Набор");

        Exception? error = Record.Exception(() => set.Add(set));

        Assert.Contains("самого себя", error!.Message);
    }

    [Fact]
    public void после_отклонённого_добавления_дерево_не_меняется()
    {
        SetPart root = NewTree();
        double before = root.Total();

        Record.Exception(() => root.Add(root));

        Assert.Equal(before, root.Total());
    }

    [Fact]
    public void часть_уже_входящую_в_набор_нельзя_добавить_повторно()
    {
        SetPart set = new SetPart("Набор");
        ItemPart mouse = new ItemPart("Мышь", 1, 2000.0);
        set.Add(mouse);

        Assert.Throws<ArgumentException>(() => set.Add(mouse));
    }

    [Fact]
    public void часть_входящую_в_глубину_дерева_нельзя_добавить_в_корень_повторно()
    {
        SetPart root = new SetPart("Заказ");
        SetPart inner = new SetPart("Набор");
        ItemPart mouse = new ItemPart("Мышь", 1, 2000.0);
        inner.Add(mouse);
        root.Add(inner);

        Assert.Throws<ArgumentException>(() => root.Add(mouse));
    }

    [Fact]
    public void одинаковые_по_значению_позиции_можно_добавить()
    {
        SetPart set = new SetPart("Набор");
        set.Add(new ItemPart("Мышь", 1, 2000.0));

        set.Add(new ItemPart("Мышь", 1, 2000.0));   // другой объект: это не повтор той же части

        Assert.Equal(4000.0, set.Total());
    }

    [Fact]
    public void добавление_пустой_части_отклоняется()
    {
        SetPart set = new SetPart("Набор");

        Assert.Throws<ArgumentNullException>(() => set.Add(null!));
    }

    // ----- вхождение -----

    [Fact]
    public void позиция_содержит_саму_себя()
    {
        ItemPart item = new ItemPart("Мышь", 1, 2000.0);

        Assert.True(item.Contains(item));
    }

    [Fact]
    public void позиция_не_содержит_другую_позицию()
    {
        ItemPart item = new ItemPart("Мышь", 1, 2000.0);

        Assert.False(item.Contains(new ItemPart("Мышь", 1, 2000.0)));
    }

    [Fact]
    public void набор_содержит_потомка_любой_глубины()
    {
        SetPart root = new SetPart("Заказ");
        SetPart inner = new SetPart("Набор");
        ItemPart mouse = new ItemPart("Мышь", 1, 2000.0);
        inner.Add(mouse);
        root.Add(inner);

        Assert.True(root.Contains(mouse));
    }

    [Fact]
    public void набор_не_содержит_постороннюю_часть()
    {
        SetPart root = NewTree();

        Assert.False(root.Contains(new ItemPart("Мышь", 1, 2000.0)));
    }

    // ----- описание дерева -----

    [Fact]
    public void описание_дерева_содержит_названия_всех_уровней()
    {
        SetPart root = NewTree();

        string text = root.Describe(0);

        Assert.Contains("Аксессуары", text);
    }

    [Fact]
    public void описание_вложенного_уровня_сдвинуто_отступом()
    {
        SetPart root = NewTree();

        string[] lines = root.Describe(0).Split('\n');

        // строки: 0 корень, 1 ноутбук, 2 игровой набор, 3 мышь, 4 «Аксессуары» (третий уровень, отступ 4 пробела)
        Assert.StartsWith("    [Аксессуары]", lines[4], StringComparison.Ordinal);
    }
}
