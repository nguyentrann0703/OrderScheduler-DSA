using OrderScheduler.Core.Models;
using OrderScheduler.Core.Comparers;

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
            var explanation = Explain(row.Order, waiting, strategy);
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

    private static string Explain(Order selected, IReadOnlyList<Order> waiting, string strategy)
    {
        if (waiting.Count == 1)
            return $"Chỉ có đơn {selected.OrderId} đã đến và chưa xử lý.";

        Comparison<Order> comparison = strategy switch
        {
            "Priority" => OrderComparers.HighestPriorityFirst,
            "SPT" => OrderComparers.ShortestProcessingTime,
            "EDD" => OrderComparers.EarliestDueDate,
            _ => OrderComparers.Fifo
        };
        // Compare the actual selection with the strongest other waiting candidate.
        // This does not schedule orders or assume this is the only other candidate.
        var other = waiting.Where(o => o.OrderId != selected.OrderId)
            .MinBy(o => o, Comparer<Order>.Create(comparison))!;
        var a = selected.OrderId;
        var b = other.OrderId;
        string? sharedCriterion;
        switch (strategy)
        {
            case "Priority":
                if (selected.Priority != other.Priority)
                    return $"{a} có mức ưu tiên {selected.Priority}, cao hơn mức {other.Priority} của {b}.";
                sharedCriterion = $"mức ưu tiên {selected.Priority}";
                break;
            case "SPT":
                if (selected.ProcessingTime != other.ProcessingTime)
                    return $"{a} cần {selected.ProcessingTime} phút đóng gói, ngắn hơn {other.ProcessingTime} phút của {b}.";
                sharedCriterion = $"thời gian đóng gói {selected.ProcessingTime} phút";
                break;
            case "EDD":
                if (selected.Deadline != other.Deadline)
                    return $"{a} có hạn hoàn thành ở phút {selected.Deadline}, sớm hơn phút {other.Deadline} của {b}.";
                sharedCriterion = $"hạn hoàn thành ở phút {selected.Deadline}";
                break;
            default:
                sharedCriterion = null;
                break;
        }

        if (selected.ArrivalTime != other.ArrivalTime)
        {
            var prefix = sharedCriterion is null ? "" : $"{a} và {b} có cùng {sharedCriterion}. ";
            return $"{prefix}{a} đến ở phút {selected.ArrivalTime}, sớm hơn {b} ở phút {other.ArrivalTime}.";
        }

        var shared = sharedCriterion is null ? "" : $" và có cùng {sharedCriterion}";
        return $"{a} và {b} cùng đến ở phút {selected.ArrivalTime}{shared}. Chọn {a} trước theo thứ tự mã đơn.";
    }
}
