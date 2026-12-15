using OrderScheduler.Core.Models;

namespace OrderScheduler.Web;

public sealed record ScheduleStep(int Start, int Finish, ScheduledOrder? Selected,
    IReadOnlyList<Order> Waiting, string Explanation)
{
    public IReadOnlyList<Order>? HeapBeforePop { get; init; }
    public string StrategyName { get; init; } = "";
}

// A reading of the completed schedule, not a second scheduling implementation.
public static class ScheduleWalkthrough
{
    public static IReadOnlyList<ScheduleStep> Build(DemoRun run)
    {
        var steps = new List<ScheduleStep>();
        var processed = new HashSet<string>(StringComparer.Ordinal);
        int previousFinish = 0;
        int selection = 0;
        foreach (var row in run.Result.ScheduledOrders)
        {
            if (row.StartTime > previousFinish)
                steps.Add(new(previousFinish, row.StartTime, null, [],
                    $"Bàn rảnh vì chưa có đơn chờ. Đơn tiếp theo đến ở phút {row.StartTime}.")
                { HeapBeforePop = run.HeapSnapshots is null ? null : Array.Empty<Order>() });

            var waiting = run.Orders
                .Where(o => o.ArrivalTime <= row.StartTime && !processed.Contains(o.OrderId))
                .OrderBy(o => o.OrderId, StringComparer.Ordinal).ToArray();
            var strategy = run.Result.StrategyName;
            var criterion = strategy switch
            {
                "Priority" => "mức ưu tiên nhỏ nhất (1 là cao nhất)",
                "SPT" => "thời gian đóng gói ngắn nhất",
                "EDD" => "hạn hoàn thành sớm nhất",
                _ => "thời điểm đến sớm nhất"
            };
            int Key(Order o) => strategy switch
            {
                "Priority" => o.Priority,
                "SPT" => o.ProcessingTime,
                "EDD" => o.Deadline,
                _ => o.ArrivalTime
            };
            var ties = waiting.Where(o => Key(o) == Key(row.Order)).ToArray();
            string tie = ties.Length > 1
                ? ties.Count(o => o.ArrivalTime == row.Order.ArrivalTime) > 1
                    ? " Cùng tiêu chí và thời điểm đến: phá hòa theo mã đơn (thứ tự từ điển)."
                    : " Cùng tiêu chí: phá hòa theo thời điểm đến sớm hơn."
                : "";
            var explanation = waiting.Length == 1
                ? $"Chỉ có đơn {row.Order.OrderId} đã đến và chưa xử lý."
                : $"{strategy}: chọn {criterion}.{tie}";
            steps.Add(new(row.StartTime, row.FinishTime, row, waiting, explanation)
            {
                HeapBeforePop = run.HeapSnapshots?[selection],
                StrategyName = strategy
            });
            selection++;
            processed.Add(row.Order.OrderId);
            previousFinish = row.FinishTime;
        }
        return steps;
    }
}
