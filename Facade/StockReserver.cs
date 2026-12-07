namespace OrderLab;

// Резерв товара: запоминает, что именно зарезервировано, чтобы резерв можно было снять.
public sealed class Reservation
{
    private readonly LineSpec[] lines;

    public Reservation(IReadOnlyList<LineSpec> lines)
    {
        if (lines is null)
            throw new ArgumentNullException(nameof(lines));

        this.lines = lines.ToArray();
    }

    public IReadOnlyList<LineSpec> Lines
    {
        get { return Array.AsReadOnly(lines); }
    }
}

// Подсистема «резервирование товара».
public interface StockReserver
{
    // Резервирует все позиции целиком или ни одной. Бросает OutOfStockException, если товара не хватает.
    Reservation Reserve(IReadOnlyList<LineSpec> lines);

    // Снимает резерв: возвращает товар на склад.
    void Release(Reservation reservation);
}

// Склад в памяти.
public sealed class InMemoryStock : StockReserver
{
    private readonly Dictionary<string, int> available = new Dictionary<string, int>();

    public void Add(string item, int count)
    {
        if (string.IsNullOrWhiteSpace(item))
            throw new ArgumentException("Название товара не может быть пустым");
        if (count <= 0)
            throw new ArgumentException("Количество должно быть больше нуля");

        available[item] = GetAvailable(item) + count;
    }

    public int GetAvailable(string item)
    {
        int count;
        if (available.TryGetValue(item, out count))
            return count;
        return 0;
    }

    public Reservation Reserve(IReadOnlyList<LineSpec> lines)
    {
        // суммируем потребность по названиям: один товар может встречаться в нескольких позициях
        Dictionary<string, int> needed = new Dictionary<string, int>();
        foreach (LineSpec line in lines)
        {
            int already;
            needed.TryGetValue(line.Item, out already);
            needed[line.Item] = already + line.Count;
        }

        // сначала проверяем ВСЁ и только потом списываем: резерв не бывает частичным
        foreach (KeyValuePair<string, int> pair in needed)
        {
            if (GetAvailable(pair.Key) < pair.Value)
                throw new OutOfStockException($"Товара '{pair.Key}' недостаточно на складе");
        }

        foreach (KeyValuePair<string, int> pair in needed)
            available[pair.Key] = GetAvailable(pair.Key) - pair.Value;

        return new Reservation(lines);
    }

    public void Release(Reservation reservation)
    {
        if (reservation is null)
            throw new ArgumentNullException(nameof(reservation));

        foreach (LineSpec line in reservation.Lines)
            available[line.Item] = GetAvailable(line.Item) + line.Count;
    }
}
