namespace OrderLab;


public interface OrderPart
{
    string Name { get; }

    // Стоимость этой части: у листа цена на количество, у узла сумма стоимостей потомков.
    double Total();

    // Количество товаров в этой части.
    int ItemsCount();

    // Входит ли часть part в эту часть: сама эта часть или любой её потомок (на любой глубине).
    bool Contains(OrderPart part);

    // Текстовое описание части с отступом по глубине вложенности.
    string Describe(int depth);
}
