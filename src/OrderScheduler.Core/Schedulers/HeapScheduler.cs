using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataStructures;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

// Phương án A: Lập lịch O(n log n) dùng Min-Heap nhị phân và đồng hồ giả lập rời rạc
public sealed class HeapScheduler : IScheduler
{
    private readonly Comparison<Order> _comparison;
    public string AlgorithmName
    {
        get { return "HeapScheduler"; }
    }
    public string StrategyName { get; }

    public HeapScheduler(Comparison<Order> comparison, string strategyName)
    {
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
        if (string.IsNullOrWhiteSpace(strategyName))
            throw new ArgumentException("Tên chiến lược không được rỗng.", nameof(strategyName));
        StrategyName = strategyName;
    }

    public HeapScheduler(SchedulingStrategy strategy)
        : this(OrderComparers.GetComparison(strategy), OrderComparers.GetDisplayName(strategy)) { }

    public ScheduleResult Schedule(IReadOnlyList<Order> orders)
        => ScheduleCore(orders, null);

    // Explicit opt-in: ordinary CLI/benchmark callers allocate no snapshots.
    public ScheduleResult ScheduleWithSnapshots(IReadOnlyList<Order> orders, Action<IReadOnlyList<Order>> beforePop)
    {
        ArgumentNullException.ThrowIfNull(beforePop);
        return ScheduleCore(orders, beforePop);
    }

    private ScheduleResult ScheduleCore(IReadOnlyList<Order> orders, Action<IReadOnlyList<Order>>? beforePop)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
            return new ScheduleResult(StrategyName, AlgorithmName, Array.Empty<ScheduledOrder>());

        var arrivals = new List<Order>(orders);
        arrivals.Sort(OrderComparers.Fifo);

        var readyHeap = new MinHeap<Order>(_comparison);
        var scheduled = new List<ScheduledOrder>(arrivals.Count);
        int time = 0, nextIdx = 0, seq = 1;

        while (nextIdx < arrivals.Count || !readyHeap.IsEmpty)
        {
            // Bàn rảnh và chưa có đơn sẵn sàng -> nhảy đồng hồ tới thời điểm đơn kế tiếp đến
            if (readyHeap.IsEmpty && nextIdx < arrivals.Count && time < arrivals[nextIdx].ArrivalTime)
                time = arrivals[nextIdx].ArrivalTime;

            while (nextIdx < arrivals.Count && arrivals[nextIdx].ArrivalTime <= time)
                readyHeap.Push(arrivals[nextIdx++]);

            if (beforePop is not null)
                beforePop(Array.AsReadOnly(readyHeap.ToArray()));

            var row = new ScheduledOrder(seq++, readyHeap.Pop(), time);
            scheduled.Add(row);
            time = row.FinishTime;
        }

        return new ScheduleResult(StrategyName, AlgorithmName, scheduled);
    }
}
