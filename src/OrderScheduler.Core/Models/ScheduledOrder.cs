namespace OrderScheduler.Core.Models;

public sealed class ScheduledOrder
{
    public int Sequence { get; }
    public Order Order { get; }
    public int StartTime { get; }
    public int FinishTime { get; }
    public int WaitingTime { get; }
    public int Lateness { get; }
    public bool IsLate { get; }
    public string StatusText
    {
        get { return IsLate ? "Trễ" : "Đúng hạn"; }
    }

    public ScheduledOrder(int sequence, Order order, int startTime)
    {
        if (sequence < 1) throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "Thứ tự phải >= 1.");
        ArgumentNullException.ThrowIfNull(order);
        if (startTime < order.ArrivalTime) throw new ArgumentOutOfRangeException(nameof(startTime), startTime, "StartTime phải >= ArrivalTime.");

        Sequence = sequence;
        Order = order;
        StartTime = startTime;
        FinishTime = startTime + order.ProcessingTime;           // Không ngắt việc giữa chừng
        WaitingTime = startTime - order.ArrivalTime;             // Chờ = bắt đầu - thời điểm đến
        Lateness = Math.Max(0, FinishTime - order.Deadline);     // Trễ = max(0, hoàn thành - hạn chót)
        IsLate = FinishTime > order.Deadline;
    }
}
