using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Comparers;

public enum SchedulingStrategy
{
    Fifo,
    HighestPriorityFirst,
    ShortestJobFirst,
    EarliestDeadlineFirst
}

public static class OrderComparers
{
    // Luật phá hòa chung: ArrivalTime tăng dần -> OrderId theo thứ tự từ điển
    public static int CompareTieBreaker(Order a, Order b)
    {
        int cmp = a.ArrivalTime.CompareTo(b.ArrivalTime);
        return cmp != 0 ? cmp : string.Compare(a.OrderId, b.OrderId, StringComparison.Ordinal);
    }

    public static int Fifo(Order a, Order b) => CompareTieBreaker(a, b);

    // Đảo dấu b vs a vì Priority = 5 cao nhất nhưng MinHeap chọn phần tử nhỏ nhất
    public static int HighestPriorityFirst(Order a, Order b)
    {
        int cmp = b.Priority.CompareTo(a.Priority);
        return cmp != 0 ? cmp : CompareTieBreaker(a, b);
    }

    public static int ShortestJobFirst(Order a, Order b)
    {
        int cmp = a.ProcessingTime.CompareTo(b.ProcessingTime);
        return cmp != 0 ? cmp : CompareTieBreaker(a, b);
    }

    public static int EarliestDeadlineFirst(Order a, Order b)
    {
        int cmp = a.Deadline.CompareTo(b.Deadline);
        return cmp != 0 ? cmp : CompareTieBreaker(a, b);
    }

    // Đảo dấu ProcessingTime để tái sử dụng MinHeap thành Max-Heap trong Moore-Hodgson
    public static int MaxProcessingTime(Order a, Order b)
    {
        int cmp = b.ProcessingTime.CompareTo(a.ProcessingTime);
        return cmp != 0 ? cmp : CompareTieBreaker(a, b);
    }

    public static Comparison<Order> GetComparison(SchedulingStrategy strategy) => strategy switch
    {
        SchedulingStrategy.Fifo => Fifo,
        SchedulingStrategy.HighestPriorityFirst => HighestPriorityFirst,
        SchedulingStrategy.ShortestJobFirst => ShortestJobFirst,
        SchedulingStrategy.EarliestDeadlineFirst => EarliestDeadlineFirst,
        _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Chiến lược không hợp lệ.")
    };

    public static string GetDisplayName(SchedulingStrategy strategy) => strategy switch
    {
        SchedulingStrategy.Fifo => "FIFO",
        SchedulingStrategy.HighestPriorityFirst => "Priority",
        SchedulingStrategy.ShortestJobFirst => "SJF",
        SchedulingStrategy.EarliestDeadlineFirst => "EDF",
        _ => strategy.ToString()
    };
}
