using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataStructures;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;
using OrderScheduler.Web;

namespace OrderScheduler.Tests;

public sealed class HeapSnapshotTests
{
    [Theory]
    [InlineData(SchedulingStrategy.HighestPriorityFirst)]
    [InlineData(SchedulingStrategy.Fifo)]
    [InlineData(SchedulingStrategy.ShortestProcessingTime)]
    [InlineData(SchedulingStrategy.EarliestDueDate)]
    public void Captures_actual_array_before_each_pop_and_preserves_it(SchedulingStrategy strategy)
    {
        var orders = new[] { 1, 4, 2, 5, 5, 3, 4 }.Select((key, i) =>
            new Order(((char)('A' + i)).ToString(), key, 0, key, key + 20)).ToArray();
        var compare = OrderComparers.GetComparison(strategy);
        var expectedHeap = new MinHeap<Order>(compare);
        foreach (var order in orders) expectedHeap.Push(order);
        var expected = expectedHeap.ToArray();
        var snapshots = new List<IReadOnlyList<Order>>();
        var result = new HeapScheduler(strategy).ScheduleWithSnapshots(orders, snapshots.Add);
        Assert.Equal(expected, snapshots[0]);
        if (strategy != SchedulingStrategy.Fifo)
            Assert.NotEqual(orders.OrderBy(o => o, Comparer<Order>.Create(compare)).Select(o => o.OrderId), snapshots[0].Select(o => o.OrderId));
        Assert.Equal(7, snapshots[0].Count);
        if (strategy == SchedulingStrategy.HighestPriorityFirst)
            Assert.Equal(new[] { "C", "B", "F", "D", "E", "G" }, snapshots[1].Select(o => o.OrderId));
        Assert.Equal(result.ScheduledOrders.Count, snapshots.Count);
        for (int turn = 0; turn < snapshots.Count; turn++)
        {
            Assert.Equal(result.ScheduledOrders[turn].Order, snapshots[turn][0]);
            for (int i = 1; i < snapshots[turn].Count; i++)
                Assert.True(compare(snapshots[turn][(i - 1) / 2], snapshots[turn][i]) <= 0);
        }
        Assert.Equal(expected, snapshots[0]);
        var ordinary = new HeapScheduler(strategy).Schedule(orders);
        Assert.Equal(ordinary.ScheduledOrders.Select(r => (r.Order.OrderId, r.StartTime, r.FinishTime)),
            result.ScheduledOrders.Select(r => (r.Order.OrderId, r.StartTime, r.FinishTime)));
    }

    [Fact]
    public void Web_maps_snapshots_to_selection_including_idle_and_ties()
    {
        var steps = ScheduleWalkthrough.Build(new DemoScheduler().Run("dynamic", "priority", "heap"));
        Assert.Equal(new[] { "C", "B" }, steps[1].HeapBeforePop!.Select(o => o.OrderId));
        Assert.Equal(new[] { 1, 3 }, steps[1].HeapBeforePop!.Select(o => o.Priority));
        Assert.Empty(steps[3].HeapBeforePop!);
        Assert.Null(steps[3].Selected);
        Assert.Equal(new[] { "D", "E" }, steps[4].HeapBeforePop!.Select(o => o.OrderId));
        Assert.All(steps.Where(s => s.Selected is not null), s => Assert.Equal(s.Selected!.Order, s.HeapBeforePop![0]));
        Assert.All(ScheduleWalkthrough.Build(new DemoScheduler().Run("dynamic", "priority", "linear")),
            s => Assert.Null(s.HeapBeforePop));
    }

    [Theory]
    [InlineData("fifo")]
    [InlineData("priority")]
    [InlineData("spt")]
    [InlineData("edd")]
    public void Four_order_web_snapshots_match_result(string strategy)
    {
        var steps = ScheduleWalkthrough.Build(new DemoScheduler().Run("static", strategy, "heap"));
        Assert.Equal(4, steps[0].HeapBeforePop!.Count);
        Assert.All(steps, s => Assert.Equal(s.Selected!.Order, s.HeapBeforePop![0]));
        foreach (var dataset in new[] { "static", "dynamic" })
            Assert.True(ScheduleComparison.AreEquivalent(
                new DemoScheduler().Run(dataset, strategy, "heap").Result,
                new DemoScheduler().Run(dataset, strategy, "linear").Result));
    }
}
