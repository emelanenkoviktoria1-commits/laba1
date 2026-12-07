namespace OrderLab;

// УЗЕЛ: набор товаров. Содержит позиции и другие наборы на любую глубину.
// Составной заказ это корневой набор.
// Методы Add и Remove объявлены ТОЛЬКО здесь, а не в интерфейсе OrderPart
// Клиент, который строит дерево, знает, что работает с набором; клиент, который обходит дерево, ничего не добавляет.
public sealed class SetPart : OrderPart
{
    private readonly string name;
    private readonly List<OrderPart> children = new List<OrderPart>();

    public SetPart(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название набора не может быть пустым");

        this.name = name;
    }

    public string Name
    {
        get { return name; }
    }

    // Число непосредственных потомков (без вложенных).
    public int ChildCount
    {
        get { return children.Count; }
    }

    // Добавляет потомка. Защита от циклов: набор нельзя добавить в самого себя и в собственного потомка,
    // а часть, которая уже входит в этот набор, нельзя добавить второй раз (иначе сумма считалась бы дважды).
    public void Add(OrderPart part)
    {
        if (part is null)
            throw new ArgumentNullException(nameof(part));
        if (part.Contains(this))
            throw new ArgumentException("Нельзя добавить набор в самого себя или в его потомка");
        if (Contains(part))
            throw new ArgumentException("Эта часть уже входит в набор");

        children.Add(part);
    }

    // Удаляет непосредственного потомка. Возвращает false, если такого потомка нет.
    public bool Remove(OrderPart part)
    {
        return children.Remove(part);
    }

    public double Total()
    {
        double total = 0;
        foreach (OrderPart child in children)
            total += child.Total();
        return total;
    }

    public int ItemsCount()
    {
        int count = 0;
        foreach (OrderPart child in children)
            count += child.ItemsCount();
        return count;
    }

    public bool Contains(OrderPart part)
    {
        if (ReferenceEquals(this, part))
            return true;

        foreach (OrderPart child in children)
        {
            if (child.Contains(part))
                return true;
        }
        return false;
    }

    public string Describe(int depth)
    {
        string text = new string(' ', depth * 2) + $"[{name}] итого {Total():F2}";
        foreach (OrderPart child in children)
            text += "\n" + child.Describe(depth + 1);
        return text;
    }
}
