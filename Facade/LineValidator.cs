namespace OrderLab;

// Подсистема «проверка позиций».
public interface LineValidator
{
    // Бросает OrderRejectedException, если позиции не прошли проверку.
    void Validate(IReadOnlyList<LineSpec> lines);
}

// Правила проверки находятся здесь, а не в фасаде.
public sealed class SimpleLineValidator : LineValidator
{
    public const int MaxCountPerLine = 100;

    public void Validate(IReadOnlyList<LineSpec> lines)
    {
        if (lines is null || lines.Count == 0)
            throw new OrderRejectedException("В заказе нет позиций");

        foreach (LineSpec line in lines)
        {
            if (line.Count > MaxCountPerLine)
                throw new OrderRejectedException(
                    $"Количество товара '{line.Item}' не может превышать {MaxCountPerLine}");
        }
    }
}
