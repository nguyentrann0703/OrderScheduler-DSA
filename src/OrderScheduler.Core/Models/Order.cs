namespace OrderScheduler.Core.Models;

public sealed class Order
{
    public string OrderId { get; }
    public int Priority { get; }
    public int ArrivalTime { get; }
    public int ProcessingTime { get; }
    public int Deadline { get; }
    public string Description { get; }
    public string Channel { get; }

    public Order(
        string orderId,
        int priority,
        int arrivalTime,
        int processingTime,
        int deadline,
        string? description = "",
        string? channel = "")
    {
        if (string.IsNullOrWhiteSpace(orderId)) throw new ArgumentException("OrderId không được trống.", nameof(orderId));
        if (priority is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(priority), priority, "Priority phải từ 1 đến 5.");
        if (arrivalTime < 0) throw new ArgumentOutOfRangeException(nameof(arrivalTime), arrivalTime, "ArrivalTime không được âm.");
        if (processingTime <= 0) throw new ArgumentOutOfRangeException(nameof(processingTime), processingTime, "ProcessingTime phải > 0.");
        if (deadline < 0) throw new ArgumentOutOfRangeException(nameof(deadline), deadline, "Deadline không được âm.");

        OrderId = orderId.Trim();
        Priority = priority;
        ArrivalTime = arrivalTime;
        ProcessingTime = processingTime;
        Deadline = deadline;
        Description = (description ?? string.Empty).Trim();
        Channel = (channel ?? string.Empty).Trim();
    }

    public override string ToString()
    {
        return $"{OrderId} (P={Priority}, Arr={ArrivalTime}, Proc={ProcessingTime}, DL={Deadline})";
    }
}
