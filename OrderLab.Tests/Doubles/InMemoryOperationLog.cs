namespace OrderLab.Tests.Doubles;

// Журнал в памяти: тест читает записанные сообщения.
public sealed class InMemoryOperationLog : OperationLog
{
    private readonly List<string> messages = new List<string>();

    public IReadOnlyList<string> Messages
    {
        get { return messages; }
    }

    public void Write(string message)
    {
        messages.Add(message);
    }
}
