namespace OrderLab;

public class RepositoryUnavailableException : Exception
{
    public RepositoryUnavailableException(string message) : base(message)
    {
    }
}

public class DeliveryException : Exception
{
    public DeliveryException(string message) : base(message)
    {
    }
}

public class DeliveryUnavailableException : DeliveryException
{
    public DeliveryUnavailableException(string message) : base(message)
    {
    }
}

public class OrderRejectedException : Exception
{
    public OrderRejectedException(string message) : base(message)
    {
    }
}

public class OutOfStockException : Exception
{
    public OutOfStockException(string message) : base(message)
    {
    }
}

public class NotificationException : Exception
{
    public NotificationException(string message) : base(message)
    {
    }
}