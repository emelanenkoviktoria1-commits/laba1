namespace OrderLab;

// Источник времени. Код не обращается к DateTime.Now напрямую,
// а спрашивает время у этого интерфейса: в тесте подставляется заглушка.
public interface TimeSource
{
    DateTime Now();
}

// Настоящая реализация: системные часы.
public sealed class SystemTimeSource : TimeSource
{
    public DateTime Now()
    {
        return DateTime.Now;
    }
}
