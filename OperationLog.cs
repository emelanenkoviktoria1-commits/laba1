namespace OrderLab;

public interface OperationLog
{
    void Write(string message);
}

public sealed class ConsoleOperationLog : OperationLog
{
    public void Write(string message)
    {
        Console.WriteLine("[журнал] " + message);
    }
}