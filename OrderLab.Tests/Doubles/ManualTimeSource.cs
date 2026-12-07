namespace OrderLab.Tests.Doubles;

// Часы, которые тест переводит вручную: нужны для проверки срока годности кеша.
public sealed class ManualTimeSource : TimeSource
{
    private DateTime now;

    public ManualTimeSource(DateTime now)
    {
        this.now = now;
    }

    public DateTime Now()
    {
        return now;
    }

    public void Advance(TimeSpan span)
    {
        now = now + span;
    }
}
