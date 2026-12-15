using OrderScheduler.Web;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class ScheduleWalkthroughTests
{
    [Theory]
    [InlineData("heap")]
    [InlineData("linear")]
    public void Priority_decisions_include_selected_order_and_real_idle_interval(string method)
    {
        var run = new DemoScheduler().Run("dynamic", "priority", method);
        var steps = ScheduleWalkthrough.Build(run);
        Assert.Equal(6, steps.Count);
        Assert.Equal(new[] { "A", "C", "B", null, "D", "E" }, steps.Select(s => s.Selected?.Order.OrderId));
        Assert.Equal(5, steps[1].Start);
        Assert.Equal(new[] { "B", "C" }, steps[1].Waiting.Select(o => o.OrderId));
        Assert.Contains("ưu tiên", steps[1].Explanation);
        Assert.Equal("C có mức ưu tiên 1, cao hơn mức 3 của B.", steps[1].Explanation);
        Assert.Equal((11, 15), (steps[3].Start, steps[3].Finish));
        Assert.Empty(steps[3].Waiting);
        Assert.Contains("chưa có đơn", steps[3].Explanation);
        Assert.Equal(new[] { "D", "E" }, steps[4].Waiting.Select(o => o.OrderId));
        Assert.Contains("mã đơn", steps[4].Explanation);
        Assert.Equal("D và E cùng đến ở phút 15 và có cùng mức ưu tiên 2. Chọn D trước theo thứ tự mã đơn.", steps[4].Explanation);
    }

    // These fixtures catch wrong criterion values, premature ID tie-breaking,
    // and comparisons against an irrelevant competitor in a larger waiting set.
    [Theory]
    [InlineData(SchedulingStrategy.Fifo, "primary", "B đến ở phút 1, sớm hơn C ở phút 2.")]
    [InlineData(SchedulingStrategy.Fifo, "id", "B và C cùng đến ở phút 1. Chọn B trước theo thứ tự mã đơn.")]
    [InlineData(SchedulingStrategy.HighestPriorityFirst, "primary", "B có mức ưu tiên 2, cao hơn mức 3 của C.")]
    [InlineData(SchedulingStrategy.HighestPriorityFirst, "arrival", "B và C có cùng mức ưu tiên 2. B đến ở phút 1, sớm hơn C ở phút 2.")]
    [InlineData(SchedulingStrategy.HighestPriorityFirst, "id", "B và C cùng đến ở phút 1 và có cùng mức ưu tiên 2. Chọn B trước theo thứ tự mã đơn.")]
    [InlineData(SchedulingStrategy.ShortestProcessingTime, "primary", "B cần 2 phút đóng gói, ngắn hơn 3 phút của C.")]
    [InlineData(SchedulingStrategy.ShortestProcessingTime, "arrival", "B và C có cùng thời gian đóng gói 2 phút. B đến ở phút 1, sớm hơn C ở phút 2.")]
    [InlineData(SchedulingStrategy.ShortestProcessingTime, "id", "B và C cùng đến ở phút 1 và có cùng thời gian đóng gói 2 phút. Chọn B trước theo thứ tự mã đơn.")]
    [InlineData(SchedulingStrategy.EarliestDueDate, "primary", "B có hạn hoàn thành ở phút 20, sớm hơn phút 30 của C.")]
    [InlineData(SchedulingStrategy.EarliestDueDate, "arrival", "B và C có cùng hạn hoàn thành ở phút 20. B đến ở phút 1, sớm hơn C ở phút 2.")]
    [InlineData(SchedulingStrategy.EarliestDueDate, "id", "B và C cùng đến ở phút 1 và có cùng hạn hoàn thành ở phút 20. Chọn B trước theo thứ tự mã đơn.")]
    public void Explanation_uses_the_decisive_comparison_with_the_closest_competitor(
        SchedulingStrategy strategy, string tie, string expected)
    {
        Order[] orders = [
            new("X", 5, 0, 10, 100),
            new("A", 5, 3, 9, 90), // ID-first enumeration must not pick this weaker competitor.
            new("C", tie == "primary" ? 3 : 2, tie == "id" ? 1 : 2,
                tie == "primary" ? 3 : 2, tie == "primary" ? 30 : 20),
            new("B", 2, 1, 2, 20),
            new("FUTURE", 1, 100, 1, 1)
        ];
        foreach (IScheduler scheduler in new IScheduler[] { new HeapScheduler(strategy), new LinearScanScheduler(strategy) })
        {
            var result = scheduler.Schedule(orders);
            var step = ScheduleWalkthrough.Build(new DemoRun(orders, result))[1];
            Assert.Equal("B", step.Selected!.Order.OrderId);
            Assert.Equal(3, step.Waiting.Count);
            Assert.Equal(expected, step.Explanation);
            Assert.DoesNotContain("FUTURE", step.Explanation);
            Assert.DoesNotContain("chỉ", step.Explanation, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("fifo")]
    [InlineData("priority")]
    [InlineData("spt")]
    [InlineData("edd")]
    public void Single_order_and_idle_explanations_remain_factual(string strategy)
    {
        foreach (var method in new[] { "heap", "linear" })
        {
            var steps = ScheduleWalkthrough.Build(new DemoScheduler().Run("dynamic", strategy, method));
            Assert.Equal("Chỉ có đơn A đã đến và chưa xử lý.", steps[0].Explanation);
            Assert.Equal("Bàn rảnh vì chưa có đơn chờ. Đơn tiếp theo đến ở phút 15.", steps.Single(s => s.Selected is null).Explanation);
        }
    }

    [Theory]
    [InlineData("dynamic", "fifo", "heap")]
    [InlineData("dynamic", "spt", "linear")]
    [InlineData("static", "edd", "heap")]
    [InlineData("static", "priority", "linear")]
    public void Walkthrough_uses_the_given_result_and_excludes_only_previously_processed_orders(string dataset, string strategy, string method)
    {
        var run = new DemoScheduler().Run(dataset, strategy, method);
        var steps = ScheduleWalkthrough.Build(run);
        Assert.Equal(run.Result.ScheduledOrders, steps.Where(s => s.Selected is not null).Select(s => s.Selected!));
        var processed = new HashSet<string>();
        foreach (var step in steps.Where(s => s.Selected is not null))
        {
            var expected = run.Orders.Where(o => o.ArrivalTime <= step.Start && !processed.Contains(o.OrderId)).Select(o => o.OrderId).Order();
            Assert.Equal(expected, step.Waiting.Select(o => o.OrderId));
            Assert.Equal(step.Selected!.StartTime, step.Start);
            Assert.Equal(step.Selected.FinishTime, step.Finish);
            processed.Add(step.Selected.Order.OrderId);
        }
        if (dataset == "static") Assert.Equal(4, steps.Count);
    }
}
