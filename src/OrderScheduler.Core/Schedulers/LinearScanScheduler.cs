using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

// Phương án B: Quét tuyến tính O(n^2) để đối chứng độ đúng và hiệu năng với HeapScheduler
public sealed class LinearScanScheduler : IScheduler
{
    private readonly Comparison<Order> _comparison;
    public string AlgorithmName
    {
        get { return "LinearScanScheduler"; }
    }
    public string StrategyName { get; }

    public LinearScanScheduler(Comparison<Order> comparison, string strategyName)
    {
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
        if (string.IsNullOrWhiteSpace(strategyName))
            throw new ArgumentException("Tên chiến lược không được rỗng.", nameof(strategyName));
        StrategyName = strategyName;
    }

    public LinearScanScheduler(SchedulingStrategy strategy)
        : this(OrderComparers.GetComparison(strategy), OrderComparers.GetDisplayName(strategy)) { }

    public ScheduleResult Schedule(IReadOnlyList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
            return new ScheduleResult(StrategyName, AlgorithmName, Array.Empty<ScheduledOrder>());

        var arrivals = new List<Order>(orders);
        arrivals.Sort(OrderComparers.Fifo);

        var ready = new List<Order>();
        var scheduled = new List<ScheduledOrder>(arrivals.Count);
        int time = 0, nextIdx = 0, seq = 1;

        while (nextIdx < arrivals.Count || ready.Count > 0)
        {
            if (ready.Count == 0 && nextIdx < arrivals.Count && time < arrivals[nextIdx].ArrivalTime)
                time = arrivals[nextIdx].ArrivalTime;

            while (nextIdx < arrivals.Count && arrivals[nextIdx].ArrivalTime <= time)
                ready.Add(arrivals[nextIdx++]);

            // Tìm đơn tốt nhất bằng quét tuyến tính O(k)
            int bestIdx = 0;
            for (int i = 1; i < ready.Count; i++)
            {
                if (_comparison(ready[i], ready[bestIdx]) < 0)
                    bestIdx = i;
            }

            Order best = ready[bestIdx];
            ready.RemoveAt(bestIdx);

            var row = new ScheduledOrder(seq++, best, time);
            scheduled.Add(row);
            time = row.FinishTime;
        }

        return new ScheduleResult(StrategyName, AlgorithmName, scheduled);
    }
}
