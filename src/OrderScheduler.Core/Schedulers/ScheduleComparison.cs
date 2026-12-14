using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

public static class ScheduleComparison
{
    public static bool AreEquivalent(ScheduleResult a, ScheduleResult b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.TotalOrders != b.TotalOrders || a.AverageWaitingTime != b.AverageWaitingTime ||
            a.TotalLateness != b.TotalLateness || a.MaxLateness != b.MaxLateness || a.LateCount != b.LateCount ||
            a.ScheduledOrders.Count != b.ScheduledOrders.Count) return false;
        return a.ScheduledOrders.Zip(b.ScheduledOrders).All(pair =>
        {
            var x = pair.First; var y = pair.Second;
            return x.Sequence == y.Sequence && x.StartTime == y.StartTime && x.FinishTime == y.FinishTime &&
                x.WaitingTime == y.WaitingTime && x.Lateness == y.Lateness && x.IsLate == y.IsLate &&
                x.Order.OrderId == y.Order.OrderId && x.Order.Priority == y.Order.Priority &&
                x.Order.ArrivalTime == y.Order.ArrivalTime && x.Order.ProcessingTime == y.Order.ProcessingTime &&
                x.Order.Deadline == y.Order.Deadline && x.Order.Description == y.Order.Description && x.Order.Channel == y.Order.Channel;
        });
    }
}
