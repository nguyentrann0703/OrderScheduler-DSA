using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
using OrderScheduler.Core.DataStructures;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class GeneratorAndParityTests
{
    [Fact]
    public void Random_IsReproducibleAcceptsZeroRejectsNegativeAndSupportsStaticBatch()
    {
        Assert.Empty(OrderDataGenerator.Generate(0, 42));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrderDataGenerator.Generate(-1, 42));
        Assert.Equal(OrderDataGenerator.Generate(50, 42).Select(ApprovedCasesTests.OrderValues), OrderDataGenerator.Generate(50, 42).Select(ApprovedCasesTests.OrderValues));
        Assert.NotEqual(OrderDataGenerator.Generate(50, 42).Select(ApprovedCasesTests.OrderValues), OrderDataGenerator.Generate(50, 43).Select(ApprovedCasesTests.OrderValues));
        Assert.All(OrderDataGenerator.Generate(50, 42, true), o => Assert.Equal(0, o.ArrivalTime));
    }

    [Fact]
    public void ThousandOrders_AllStrategiesPreservePermutationNonoverlapAndParity()
    {
        var orders = OrderDataGenerator.Generate(1000, 20261215);
        foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
        {
            var heap = new HeapScheduler(strategy).Schedule(orders);
            var linear = new LinearScanScheduler(strategy).Schedule(orders);
            SchedulerCorrectnessTests.AssertSchedulesEqual(heap, linear);
            ApprovedCasesTests.AssertInvariants(orders, heap);
            ApprovedCasesTests.AssertInvariants(orders, linear);
        }
    }

    [Fact]
    public void MonotoneFixedInput_AllStrategiesRespectAlreadyOrderedKeys()
    {
        Order[] orders = { new("A", 1, 0, 1, 11), new("B", 1, 0, 2, 12), new("C", 2, 0, 3, 13),
            new("D", 3, 0, 4, 14), new("E", 4, 0, 5, 15), new("F", 5, 0, 6, 16) };
        foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
            foreach (IScheduler scheduler in new IScheduler[] { new HeapScheduler(strategy), new LinearScanScheduler(strategy) })
            {
                var result = scheduler.Schedule(orders);
                Assert.Equal(new[] { "A", "B", "C", "D", "E", "F" }, result.ScheduledOrders.Select(r => r.Order.OrderId));
                Assert.Equal(new[] { 0, 1, 3, 6, 10, 15 }, result.ScheduledOrders.Select(r => r.StartTime));
                Assert.Equal(35.0 / 6, result.AverageWaitingTime, 9);
                Assert.Equal(5, result.MaxLateness);
                Assert.Equal(1, result.LateCount);
                ApprovedCasesTests.AssertInvariants(orders, result);
            }
    }

    [Fact]
    public void PriorityOneIsHighest_MatchesAscendingDotNetPriorityQueueOracleAndTieBreakers()
    {
        Order[] sample4 =
        {
            new("A", 4, 0, 6, 15),
            new("B", 1, 0, 4, 10),
            new("C", 3, 0, 2, 12),
            new("D", 2, 0, 5, 6)
        };
        var minHeap = new MinHeap<Order>(OrderComparers.HighestPriorityFirst);
        foreach (var order in sample4) minHeap.Push(order);
        Assert.Equal(new[] { "B", "D", "C", "A" }, minHeap.ToArray().Select(o => o.OrderId));

        Order[] tieAndLevels =
        {
            new("P5", 5, 0, 2, 30),
            new("P2B", 2, 3, 2, 30),
            new("P1Z", 1, 2, 2, 30),
            new("P1B", 1, 1, 2, 30),
            new("P1A", 1, 1, 2, 30),
            new("P4", 4, 1, 2, 30),
            new("P3", 3, 1, 2, 30),
            new("P2A", 2, 2, 2, 30)
        };

        var heap = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(tieAndLevels);
        var linear = new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(tieAndLevels);
        var oracle = ScheduleWithDotNetPriorityQueueOracle(tieAndLevels);

        Assert.Equal(new[] { "P5", "P1A", "P1B", "P1Z", "P2A", "P2B", "P3", "P4" }, heap.ScheduledOrders.Select(r => r.Order.OrderId));
        Assert.True(ScheduleComparison.AreEquivalent(heap, linear));
        Assert.True(ScheduleComparison.AreEquivalent(heap, oracle));
    }

    [Theory]
    [InlineData(100, 239.36, 78, 585)]
    [InlineData(500, 1164.156, 425, 2782)]
    [InlineData(1000, 2265.498, 859, 5282)]
    public void RandomSeed20261215_MatchesDotNetPriorityQueueOracleAndPreservesMappedMetrics(
        int count, double expectedAvgWait, int expectedLateCount, int expectedMaxLateness)
    {
        var orders = OrderDataGenerator.Generate(count, 20261215);
        var heap = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(orders);
        var linear = new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(orders);
        var oracle = ScheduleWithDotNetPriorityQueueOracle(orders);

        Assert.True(ScheduleComparison.AreEquivalent(heap, linear));
        Assert.True(ScheduleComparison.AreEquivalent(heap, oracle));
        Assert.Equal(expectedAvgWait, heap.AverageWaitingTime, 9);
        Assert.Equal(expectedLateCount, heap.LateCount);
        Assert.Equal(expectedMaxLateness, heap.MaxLateness);
    }

    private static ScheduleResult ScheduleWithDotNetPriorityQueueOracle(IReadOnlyList<Order> orders)
    {
        var arrivals = new List<Order>(orders);
        arrivals.Sort(OrderComparers.Fifo);
        var keyComparer = Comparer<(int Priority, int ArrivalTime, string OrderId)>.Create((x, y) =>
        {
            int c = x.Priority.CompareTo(y.Priority);
            if (c != 0) return c;
            c = x.ArrivalTime.CompareTo(y.ArrivalTime);
            return c != 0 ? c : string.Compare(x.OrderId, y.OrderId, StringComparison.Ordinal);
        });
        var pq = new PriorityQueue<Order, (int Priority, int ArrivalTime, string OrderId)>(keyComparer);
        var scheduled = new List<ScheduledOrder>(arrivals.Count);
        int time = 0, nextIdx = 0, seq = 1;
        while (nextIdx < arrivals.Count || pq.Count > 0)
        {
            if (pq.Count == 0 && nextIdx < arrivals.Count && time < arrivals[nextIdx].ArrivalTime)
                time = arrivals[nextIdx].ArrivalTime;
            while (nextIdx < arrivals.Count && arrivals[nextIdx].ArrivalTime <= time)
            {
                Order o = arrivals[nextIdx++];
                pq.Enqueue(o, (o.Priority, o.ArrivalTime, o.OrderId));
            }
            scheduled.Add(new ScheduledOrder(seq++, pq.Dequeue(), time));
            time = scheduled[^1].FinishTime;
        }
        return new ScheduleResult("Priority", "DotNetPriorityQueueOracle", scheduled);
    }

    [Fact]
    public void TwelveEqualKeys_ReversedInputUsesOrdinalIdForEveryStrategy()
    {
        var orders = Enumerable.Range(1, 12).Reverse().Select(i => new Order($"T{i:D2}", 3, 0, 2, 30)).ToList();
        foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
            foreach (IScheduler scheduler in new IScheduler[] { new HeapScheduler(strategy), new LinearScanScheduler(strategy) })
            {
                var result = scheduler.Schedule(orders);
                Assert.Equal(Enumerable.Range(1, 12).Select(i => $"T{i:D2}"), result.ScheduledOrders.Select(r => r.Order.OrderId));
                Assert.Equal(Enumerable.Range(0, 12).Select(i => i * 2), result.ScheduledOrders.Select(r => r.StartTime));
                Assert.Equal(11, result.AverageWaitingTime);
                Assert.Equal(0, result.LateCount);
                ApprovedCasesTests.AssertInvariants(orders, result);
            }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ScheduleComparison_NullArgumentIdentifiesOffendingParameter(bool nullFirst)
    {
        var empty = new ScheduleResult("Priority", "Heap", Array.Empty<ScheduledOrder>());
        var exception = Assert.Throws<ArgumentNullException>(() => nullFirst
            ? ScheduleComparison.AreEquivalent(null!, empty)
            : ScheduleComparison.AreEquivalent(empty, null!));
        Assert.Equal(nullFirst ? "a" : "b", exception.ParamName);
    }

    [Fact]
    public void ScheduleComparison_RejectsDifferentMetricsAndRows()
    {
        var a = new Order("A", 3, 0, 3, 9);
        var b = new Order("B", 3, 0, 3, 9);
        var original = new ScheduleResult("Priority", "Heap", new[] { new ScheduledOrder(1, a, 0) });
        Assert.True(ScheduleComparison.AreEquivalent(original, new ScheduleResult("Priority", "Linear", new[] { new ScheduledOrder(1, a, 0) })));
        Assert.False(ScheduleComparison.AreEquivalent(original, new ScheduleResult("Priority", "Linear", new[] { new ScheduledOrder(1, b, 0) })));
        Assert.False(ScheduleComparison.AreEquivalent(original, new ScheduleResult("Priority", "Linear", new[] { new ScheduledOrder(1, a, 1) })));
        var differentDeadline = new Order("A", 3, 0, 3, 1);
        Assert.False(ScheduleComparison.AreEquivalent(original, new ScheduleResult("Priority", "Linear", new[] { new ScheduledOrder(1, differentDeadline, 0) })));
    }
}
