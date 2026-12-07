namespace OrderLab;

// Подсистема «уведомление».
public interface OrderNotifier
{
    // Бросает NotificationException, если уведомление не отправлено.
    void Notify(Customer customer, string message);
}

// Настоящая реализация: вывод в консоль.
public sealed class ConsoleOrderNotifier : OrderNotifier
{
    public void Notify(Customer customer, string message)
    {
        Console.WriteLine($"[уведомление для {customer.Name}] {message}");
    }
}
