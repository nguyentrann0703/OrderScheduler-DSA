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

    public static int Fifo(Order a, Order b)
    {
        return CompareTieBreaker(a, b);
    }

    // Priority = 1 là cao nhất (5 là thấp nhất), cùng chiều tăng dần với MinHeap
    public static int HighestPriorityFirst(Order a, Order b)
    {
        int cmp = a.Priority.CompareTo(b.Priority);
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

    public static Comparison<Order> GetComparison(SchedulingStrategy strategy)
    {
        switch (strategy)
        {
            case SchedulingStrategy.Fifo:
                return Fifo;
            case SchedulingStrategy.HighestPriorityFirst:
                return HighestPriorityFirst;
            case SchedulingStrategy.ShortestJobFirst:
                return ShortestJobFirst;
            case SchedulingStrategy.EarliestDeadlineFirst:
                return EarliestDeadlineFirst;
            default:
                throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Chiến lược không hợp lệ.");
        }
    }

    public static string GetDisplayName(SchedulingStrategy strategy)
    {
        switch (strategy)
        {
            case SchedulingStrategy.Fifo:
                return "FIFO";
            case SchedulingStrategy.HighestPriorityFirst:
                return "Priority";
            case SchedulingStrategy.ShortestJobFirst:
                return "SJF";
            case SchedulingStrategy.EarliestDeadlineFirst:
                return "EDF";
            default:
                return strategy.ToString();
        }
    }
}
