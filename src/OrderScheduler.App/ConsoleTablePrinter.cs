using System.Globalization;
using OrderScheduler.Core.Models;

namespace OrderScheduler.App;

internal static class ConsoleTablePrinter
{
    public static void PrintOrdersTable(string title, IReadOnlyList<Order> orders, int maxRows = 25)
    {
        Console.WriteLine($"\n--- {title} (Tổng: {orders.Count} đơn) ---");
        if (orders.Count == 0) { Console.WriteLine("(Danh sách rỗng)"); return; }

        Console.WriteLine($"{"STT",-4} | {"OrderId",-10} | {"Prio",4} | {"Arrival",7} | {"Proc",5} | {"Deadline",8} | {"Kênh",-15} | Mô tả");
        Console.WriteLine(new string('-', 92));

        int show = Math.Min(orders.Count, maxRows);
        for (int i = 0; i < show; i++)
        {
            Order o = orders[i];
            Console.WriteLine($"{i + 1,-4} | {o.OrderId,-10} | {o.Priority,4} | {o.ArrivalTime,7} | {o.ProcessingTime,5} | {o.Deadline,8} | {Truncate(o.Channel, 15),-15} | {o.Description}");
        }
        if (orders.Count > maxRows) Console.WriteLine($"... (ẩn {orders.Count - maxRows} đơn còn lại)");
    }

    public static void PrintScheduleResult(ScheduleResult result, int maxRows = 30)
    {
        Console.WriteLine($"\n=== {result.StrategyName} [{result.AlgorithmName}] ===");
        if (result.TotalOrders == 0) { Console.WriteLine("(Không có đơn hàng)"); return; }

        Console.WriteLine($"{"Thứ tự",-7} | {"OrderId",-10} | {"Arrival",7} | {"Start",6} | {"Finish",6} | {"Wait",5} | {"Deadline",8} | {"Lateness",8} | Trạng thái");
        Console.WriteLine(new string('-', 90));

        int show = Math.Min(result.ScheduledOrders.Count, maxRows);
        for (int i = 0; i < show; i++)
        {
            ScheduledOrder r = result.ScheduledOrders[i];
            Console.WriteLine($"{r.Sequence,-7} | {r.Order.OrderId,-10} | {r.Order.ArrivalTime,7} | {r.StartTime,6} | {r.FinishTime,6} | {r.WaitingTime,5} | {r.Order.Deadline,8} | {r.Lateness,8} | {r.StatusText}");
        }
        if (result.ScheduledOrders.Count > maxRows) Console.WriteLine($"... (ẩn {result.ScheduledOrders.Count - maxRows} dòng)");

        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "Tổng kết: Chờ TB = {0:F2} phút | Max Trễ = {1} | Tổng Trễ = {2} | Đơn trễ = {3}/{4}",
            result.AverageWaitingTime, result.MaxLateness, result.TotalLateness, result.LateCount, result.TotalOrders));
    }

    public static void PrintComparisonSummary(string title, IReadOnlyList<ScheduleResult> results)
    {
        Console.WriteLine($"\n=== {title} ===");
        Console.WriteLine($"{"Chiến lược (Thuật toán)",-38} | {"Đơn",4} | {"TB Chờ",8} | {"Max Trễ",7} | {"Tổng Trễ",8} | {"Đơn trễ",7}");
        Console.WriteLine(new string('-', 88));

        foreach (ScheduleResult r in results)
        {
            string label = Truncate($"{r.StrategyName} ({r.AlgorithmName})", 38);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0,-38} | {1,4} | {2,8:F2} | {3,7} | {4,8} | {5,7}",
                label, r.TotalOrders, r.AverageWaitingTime, r.MaxLateness, r.TotalLateness, r.LateCount));
        }
    }

    private static string Truncate(string s, int max)
        => string.IsNullOrEmpty(s) || s.Length <= max ? s : s[..(max - 3)] + "...";
}
