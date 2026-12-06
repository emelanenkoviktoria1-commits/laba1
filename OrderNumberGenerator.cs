namespace OrderLab;

public interface OrderNumberGenerator
{
    // Выдаёт следующий номер заказа. Номера положительные и не повторяются.
    int Next();
}

public sealed class SequentialOrderNumberGenerator : OrderNumberGenerator
{
    private int last;

    // новый генератор начинает с номера 1
    public SequentialOrderNumberGenerator() : this(0)
    {
    }

    // генератор, продолжающий нумерацию после уже выданного номера lastIssued
    public SequentialOrderNumberGenerator(int lastIssued)
    {
        if (lastIssued < 0)
            throw new ArgumentException("Последний выданный номер не может быть отрицательным");

        last = lastIssued;
    }

    // Interlocked.Increment увеличивает счётчик атомарно: два потока не получат один номер
    public int Next()
    {
        return Interlocked.Increment(ref last);
    }
}
