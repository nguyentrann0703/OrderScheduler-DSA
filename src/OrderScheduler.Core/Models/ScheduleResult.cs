namespace OrderScheduler.Core.Models;

public sealed class ScheduleResult
{
    public string StrategyName { get; }
    public string AlgorithmName { get; }
    public IReadOnlyList<ScheduledOrder> ScheduledOrders { get; }
    public int TotalOrders { get; }
    public double AverageWaitingTime { get; }
    public int LateCount { get; }
    public int MaxLateness { get; }
    public long TotalLateness { get; }

    public ScheduleResult(string strategyName, string algorithmName, IReadOnlyList<ScheduledOrder> scheduledOrders)
    {
        if (string.IsNullOrWhiteSpace(strategyName)) throw new ArgumentException("Tên chiến lược không được rỗng.", nameof(strategyName));
        if (string.IsNullOrWhiteSpace(algorithmName)) throw new ArgumentException("Tên thuật toán không được rỗng.", nameof(algorithmName));
        ArgumentNullException.ThrowIfNull(scheduledOrders);

        StrategyName = strategyName;
        AlgorithmName = algorithmName;
        ScheduledOrders = scheduledOrders;
        TotalOrders = scheduledOrders.Count;

        if (TotalOrders == 0) return;

        long totalWait = 0;
        long totalLate = 0;
        int maxLate = 0;
        int lateCount = 0;

        foreach (ScheduledOrder item in scheduledOrders)
        {
            totalWait += item.WaitingTime;
            totalLate += item.Lateness;
            if (item.Lateness > maxLate) maxLate = item.Lateness;
            if (item.IsLate) lateCount++;
        }

        AverageWaitingTime = (double)totalWait / TotalOrders;
        TotalLateness = totalLate;
        MaxLateness = maxLate;
        LateCount = lateCount;
    }
}
