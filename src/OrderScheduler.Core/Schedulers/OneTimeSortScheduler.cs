using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

// Phương án C: Sắp xếp một lần O(n log n); chỉ chuẩn xác khi mọi đơn có ArrivalTime == 0
public sealed class OneTimeSortScheduler : IScheduler
{
    private readonly Comparison<Order> _comparison;
    public string AlgorithmName => "OneTimeSortScheduler";
    public string StrategyName { get; }

    public OneTimeSortScheduler(Comparison<Order> comparison, string strategyName)
    {
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
        if (string.IsNullOrWhiteSpace(strategyName))
            throw new ArgumentException("Tên chiến lược không được rỗng.", nameof(strategyName));
        StrategyName = strategyName;
    }

    public OneTimeSortScheduler(SchedulingStrategy strategy)
        : this(OrderComparers.GetComparison(strategy), OrderComparers.GetDisplayName(strategy)) { }

    public ScheduleResult Schedule(IReadOnlyList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
            return new ScheduleResult(StrategyName, AlgorithmName, Array.Empty<ScheduledOrder>());

        var sorted = new List<Order>(orders);
        sorted.Sort(_comparison);

        var scheduled = new List<ScheduledOrder>(sorted.Count);
        int time = 0;

        for (int i = 0; i < sorted.Count; i++)
        {
            Order order = sorted[i];
            if (time < order.ArrivalTime)
                time = order.ArrivalTime;

            var row = new ScheduledOrder(i + 1, order, time);
            scheduled.Add(row);
            time = row.FinishTime;
        }

        return new ScheduleResult(StrategyName, AlgorithmName, scheduled);
    }
}
