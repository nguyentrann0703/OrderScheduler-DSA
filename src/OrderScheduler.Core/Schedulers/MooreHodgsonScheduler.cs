using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataStructures;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

// Thuật toán Moore-Hodgson tối thiểu hóa số đơn trễ hạn cho lô đơn đầu ca (ArrivalTime == 0)
public sealed class MooreHodgsonScheduler : IScheduler
{
    public string AlgorithmName => "MooreHodgsonScheduler";
    public string StrategyName => "Moore-Hodgson";

    public ScheduleResult Schedule(IReadOnlyList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        foreach (Order order in orders)
        {
            if (order.ArrivalTime > 0)
                throw new ArgumentException($"Moore-Hodgson chỉ áp dụng cho lô đầu ca (ArrivalTime == 0), đơn '{order.OrderId}' có ArrivalTime = {order.ArrivalTime}.", nameof(orders));
        }

        if (orders.Count == 0)
            return new ScheduleResult(StrategyName, AlgorithmName, Array.Empty<ScheduledOrder>());

        var edfOrders = new List<Order>(orders);
        edfOrders.Sort(OrderComparers.EarliestDeadlineFirst);

        // Dùng MinHeap với MaxProcessingTime để đóng vai trò Max-Heap theo thời gian xử lý
        var maxHeap = new MinHeap<Order>(OrderComparers.MaxProcessingTime);
        var rejected = new List<Order>();
        long totalTime = 0;

        foreach (Order current in edfOrders)
        {
            maxHeap.Push(current);
            totalTime += current.ProcessingTime;

            // Quá hạn -> loại bỏ đơn có thời gian đóng gói lâu nhất đang giữ
            if (totalTime > current.Deadline)
            {
                Order longest = maxHeap.Pop();
                totalTime -= longest.ProcessingTime;
                rejected.Add(longest);
            }
        }

        var accepted = new List<Order>(maxHeap.Count);
        while (!maxHeap.IsEmpty)
            accepted.Add(maxHeap.Pop());

        accepted.Sort(OrderComparers.EarliestDeadlineFirst);
        rejected.Sort(OrderComparers.EarliestDeadlineFirst);

        var scheduled = new List<ScheduledOrder>(edfOrders.Count);
        int time = 0, seq = 1;

        foreach (Order order in accepted.Concat(rejected))
        {
            var row = new ScheduledOrder(seq++, order, time);
            scheduled.Add(row);
            time = row.FinishTime;
        }

        return new ScheduleResult(StrategyName, AlgorithmName, scheduled);
    }
}
