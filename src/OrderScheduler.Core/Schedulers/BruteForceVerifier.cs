using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

public sealed record BruteForceOptimalResult(
    int PermutationsChecked,
    double OptimalAverageWaitingTime,
    int OptimalMaxLateness,
    int OptimalLateCount);

// Vét cạn n! hoán vị (n <= 8, ArrivalTime == 0) để đối chứng nghiệm tối ưu của SJF, EDF, Moore-Hodgson
public static class BruteForceVerifier
{
    public const int MaxSupportedOrders = 8;

    public static BruteForceOptimalResult FindOptimal(IReadOnlyList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count > MaxSupportedOrders)
            throw new ArgumentOutOfRangeException(nameof(orders), orders.Count, $"Chỉ hỗ trợ tối đa {MaxSupportedOrders} đơn.");

        foreach (Order order in orders)
        {
            if (order.ArrivalTime > 0)
                throw new ArgumentException($"BruteForceVerifier chỉ hỗ trợ ArrivalTime == 0 (đơn '{order.OrderId}' có ArrivalTime = {order.ArrivalTime}).", nameof(orders));
        }

        int n = orders.Count;
        if (n == 0) return new BruteForceOptimalResult(0, 0.0, 0, 0);

        var work = new Order[n];
        for (int i = 0; i < n; i++) work[i] = orders[i];

        int checkedCount = 0;
        long bestTotalWait = long.MaxValue;
        int bestMaxLate = int.MaxValue;
        int bestLateCount = int.MaxValue;

        void Evaluate()
        {
            checkedCount++;
            int time = 0, maxLate = 0, lateCount = 0;
            long totalWait = 0;

            for (int i = 0; i < n; i++)
            {
                Order o = work[i];
                totalWait += time;
                int finish = time + o.ProcessingTime;
                int late = Math.Max(0, finish - o.Deadline);
                if (late > maxLate) maxLate = late;
                if (finish > o.Deadline) lateCount++;
                time = finish;
            }

            if (totalWait < bestTotalWait) bestTotalWait = totalWait;
            if (maxLate < bestMaxLate) bestMaxLate = maxLate;
            if (lateCount < bestLateCount) bestLateCount = lateCount;
        }

        void Permute(int start)
        {
            if (start == n) { Evaluate(); return; }
            for (int i = start; i < n; i++)
            {
                (work[start], work[i]) = (work[i], work[start]);
                Permute(start + 1);
                (work[start], work[i]) = (work[i], work[start]);
            }
        }

        Permute(0);
        return new BruteForceOptimalResult(checkedCount, (double)bestTotalWait / n, bestMaxLate, bestLateCount);
    }
}
