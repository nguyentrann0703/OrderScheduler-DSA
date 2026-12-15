using System.Globalization;
using OrderScheduler.Core.Models;

namespace OrderScheduler.App;

internal static class ConsoleTablePrinter
{
    private static readonly CultureInfo DisplayCulture = CultureInfo.GetCultureInfo("vi-VN");

    public static void PrintOrdersTable(string title, IReadOnlyList<Order> orders, int maxRows = 25)
    {
        Console.WriteLine($"\n--- {title} (Tổng: {orders.Count} đơn; thời gian: phút) ---");
        if (orders.Count == 0) { Console.WriteLine("(Không có đơn hàng)"); return; }

        var rows = orders.Take(maxRows).Select(o => new[]
        {
            o.OrderId, $"{o.Priority}", $"{o.ArrivalTime}", $"{o.ProcessingTime}", $"{o.Deadline}"
        }).ToArray();
        PrintTable(["Mã đơn", "Mức ưu tiên", "Thời điểm đến", "Thời gian xử lý", "Hạn hoàn thành"], rows, 1, 2, 3, 4);
        if (orders.Count > maxRows) Console.WriteLine($"... (ẩn {orders.Count - maxRows} đơn còn lại)");
    }

    public static void PrintScheduleResult(ScheduleResult result)
    {
        Console.WriteLine($"\n=== Lịch xử lý — {result.StrategyName} · {AlgorithmLabel(result.AlgorithmName)} ===");
        if (result.TotalOrders == 0) { Console.WriteLine("(Không có đơn hàng)"); return; }
        Console.WriteLine("Đơn vị thời gian: phút.");

        var rows = result.ScheduledOrders.Select(r => new[]
        {
            $"{r.Sequence}", r.Order.OrderId, $"{r.Order.ArrivalTime}", $"{r.StartTime}", $"{r.FinishTime}",
            $"{r.WaitingTime}", $"{r.Order.Deadline}", $"{r.Lateness}", r.IsLate ? "Trễ hạn" : "Đúng hạn"
        }).ToArray();
        PrintTable(["Thứ tự", "Mã đơn", "Đến", "Bắt đầu", "Hoàn thành", "Chờ", "Hạn", "Trễ", "Trạng thái"], rows, 0, 2, 3, 4, 5, 6, 7);

        Console.WriteLine($"Thời gian chờ trung bình: {FormatAverage(result.AverageWaitingTime)} phút");
        Console.WriteLine($"Độ trễ lớn nhất: {result.MaxLateness} phút");
        Console.WriteLine($"Tổng độ trễ: {result.TotalLateness} phút");
        Console.WriteLine($"Số đơn trễ hạn: {result.LateCount}/{result.TotalOrders}");
    }

    public static void PrintComparisonSummary(string title, IReadOnlyList<ScheduleResult> results)
    {
        if (results.Count == 0) { Console.WriteLine("(Không có đơn hàng)"); return; }
        Console.WriteLine($"\n=== {title} — {results[0].TotalOrders} đơn · {AlgorithmLabel(results[0].AlgorithmName)} ===");
        Console.WriteLine("Đơn vị thời gian: phút.");
        if (results[0].TotalOrders == 0) { Console.WriteLine("(Không có đơn hàng)"); return; }

        var rows = results.Select(r => new[]
        {
            r.StrategyName, SummarySequence(r), FormatAverage(r.AverageWaitingTime),
            $"{r.MaxLateness}", $"{r.TotalLateness}", $"{r.LateCount}"
        }).ToArray();
        PrintTable(["Chiến lược", "Thứ tự xử lý", "Chờ trung bình", "Trễ lớn nhất", "Tổng độ trễ", "Số đơn trễ hạn"], rows, 2, 3, 4, 5);
    }

    private static string FormatAverage(double value)
    {
        return value.ToString("F2", DisplayCulture);
    }

    private static string AlgorithmLabel(string name)
    {
        switch (name)
        {
            case "HeapScheduler":
                return "Binary Heap";
            case "LinearScanScheduler":
                return "Danh sách tuyến tính";
            default:
                return name;
        }
    }

    private static string SummarySequence(ScheduleResult result)
    {
        const int maxLength = 48;
        string sequence = string.Join(" → ", result.ScheduledOrders.Select(r => r.Order.OrderId));
        if (sequence.Length <= maxLength) return sequence;
        int boundary = sequence.LastIndexOf(" → ", maxLength - " → ...".Length, StringComparison.Ordinal);
        return boundary >= 0 ? sequence[..boundary] + " → ..." : sequence[..(maxLength - 3)] + "...";
    }

    private static void PrintTable(string[] headers, IReadOnlyList<string[]> rows, params int[] numericColumns)
    {
        int[] widths = headers.Select((header, i) => Math.Max(header.Length, rows.Select(row => row[i].Length).DefaultIfEmpty().Max())).ToArray();
        string FormatRow(string[] cells) => string.Join(" | ", cells.Select((cell, i) =>
            numericColumns.Contains(i) ? cell.PadLeft(widths[i]) : cell.PadRight(widths[i])));
        string heading = FormatRow(headers);
        Console.WriteLine(heading);
        Console.WriteLine(new string('-', heading.Length));
        foreach (string[] row in rows) Console.WriteLine(FormatRow(row));
    }
}
