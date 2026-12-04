using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

// Baseline FIFO dùng Queue<Order> của .NET (Enqueue/Dequeue O(1), sắp đầu vào O(n log n))
public sealed class FifoQueueScheduler : IScheduler
{
    public string AlgorithmName => "FifoQueueScheduler";
    public string StrategyName => "FIFO";

    public ScheduleResult Schedule(IReadOnlyList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
            return new ScheduleResult(StrategyName, AlgorithmName, Array.Empty<ScheduledOrder>());

        var sorted = new List<Order>(orders);
        sorted.Sort(OrderComparers.Fifo);

        var queue = new Queue<Order>(sorted);
        var scheduled = new List<ScheduledOrder>(sorted.Count);
        int time = 0, seq = 1;

        while (queue.Count > 0)
        {
            Order order = queue.Dequeue();
            if (time < order.ArrivalTime)
                time = order.ArrivalTime;

            var row = new ScheduledOrder(seq++, order, time);
            scheduled.Add(row);
            time = row.FinishTime;
        }

        return new ScheduleResult(StrategyName, AlgorithmName, scheduled);
    }
}
