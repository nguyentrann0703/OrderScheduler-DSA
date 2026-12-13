using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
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
        Order[] orders = { new("A", 5, 0, 1, 11), new("B", 5, 0, 2, 12), new("C", 4, 0, 3, 13),
            new("D", 3, 0, 4, 14), new("E", 2, 0, 5, 15), new("F", 1, 0, 6, 16) };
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
