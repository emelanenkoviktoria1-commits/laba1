namespace OrderLab.Tests.Doubles;

// Подставной генератор номеров: всегда возвращает заданный номер и считает, сколько раз его спросили.
// Заглушка (возвращает заданное значение) и шпион (запоминает число вызовов) в одном классе.
public sealed class FixedOrderNumberGenerator : OrderNumberGenerator
{
    private readonly int value;
    private int callCount;

    public FixedOrderNumberGenerator(int value)
    {
        this.value = value;
    }

    public int CallCount
    {
        get { return callCount; }
    }

    public int Next()
    {
        callCount++;
        return value;
    }
}
