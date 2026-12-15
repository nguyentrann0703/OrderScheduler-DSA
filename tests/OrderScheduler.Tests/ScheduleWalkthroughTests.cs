using OrderScheduler.Web;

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
        Assert.Equal((11, 15), (steps[3].Start, steps[3].Finish));
        Assert.Empty(steps[3].Waiting);
        Assert.Contains("chưa có đơn", steps[3].Explanation);
        Assert.Equal(new[] { "D", "E" }, steps[4].Waiting.Select(o => o.OrderId));
        Assert.Contains("mã đơn", steps[4].Explanation);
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
